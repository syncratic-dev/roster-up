using System.Security.Cryptography;
using VolleyballApp.Application.Common;
using VolleyballApp.Application.Games;
using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Groups;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Application.Groups;

public sealed class GroupService(
    ICurrentUserService currentUserService,
    IGroupStore groupStore)
{
    private const string JoinCodeCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async Task<GroupDetailsResponse> CreateAsync(
        CreateGroupRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var group = Group.Create(
            profile.Id,
            request.Name,
            request.Description,
            await GenerateGroupJoinCodeAsync(cancellationToken),
            now);

        await groupStore.AddAsync(group, cancellationToken);
        await groupStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(group, profile.Id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<GroupSummaryResponse>> ListAsync(
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var groups = await groupStore.ListForMemberAsync(profile.Id, cancellationToken);

        return groups
            .OrderBy(group => group.Name)
            .Select(group => ToSummaryResponse(group, profile.Id))
            .ToList();
    }

    public async Task<GroupDetailsResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var group = await groupStore.GetByIdAsync(id, cancellationToken);
        if (group is null || !group.HasMember(profile.Id))
        {
            return null;
        }

        return await ToDetailsResponseAsync(group, profile.Id, cancellationToken);
    }

    public async Task<GroupDetailsResponse> JoinByCodeAsync(
        JoinGroupByCodeRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var group = await groupStore.GetByJoinCodeAsync(NormalizeJoinCode(request.JoinCode), cancellationToken)
            ?? throw new InvalidOperationException("Group join code was not found.");

        var now = DateTime.UtcNow;
        var member = group.Join(profile.Id, now, out var isNewMember);
        if (isNewMember)
        {
            await groupStore.AddMemberAsync(member, cancellationToken);
            await AddMemberToGroupGamesAsync(group.Id, profile.Id, now, cancellationToken);
        }

        await groupStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(group, profile.Id, cancellationToken);
    }

    public async Task<GameDetailsResponse> CreateGameAsync(
        Guid groupId,
        CreateGroupGameRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var group = await groupStore.GetByIdAsync(groupId, cancellationToken)
            ?? throw new InvalidOperationException("Group was not found.");

        if (group.OwnerProfileId != profile.Id)
        {
            throw new UnauthorizedAccessException("Only the group owner can create group games.");
        }

        if (request.Visibility == GameVisibility.Public)
        {
            throw new InvalidOperationException("Group games cannot be public by default in this slice.");
        }

        var now = DateTime.UtcNow;
        var game = Game.Create(
            profile.Id,
            group.Id,
            request.Title,
            request.Location,
            request.ScheduledStartUtc,
            request.Notes,
            request.MaxPlayers,
            request.Visibility,
            await GenerateGameJoinCodeAsync(cancellationToken),
            now);

        var expectedMemberCount = group.Members.Count;
        if (request.MaxPlayers < expectedMemberCount)
        {
            throw new InvalidOperationException("Max players cannot be lower than the group member count.");
        }

        foreach (var member in group.Members)
        {
            var participant = game.AddGroupParticipant(
                member.PlayerProfileId,
                now,
                out var isNewParticipant);
            if (isNewParticipant)
            {
                await groupStore.AddGameParticipantAsync(participant, cancellationToken);
            }
        }

        await groupStore.AddGameAsync(game, cancellationToken);
        await groupStore.SaveChangesAsync(cancellationToken);

        return await ToGameDetailsResponseAsync(game, group.Name, profile.Id, cancellationToken);
    }

    public async Task<GroupDetailsResponse> RecycleJoinCodeAsync(
        Guid groupId,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var group = await groupStore.GetByIdAsync(groupId, cancellationToken)
            ?? throw new InvalidOperationException("Group was not found.");

        group.RecycleJoinCode(
            profile.Id,
            await GenerateGroupJoinCodeAsync(cancellationToken),
            DateTime.UtcNow);
        await groupStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(group, profile.Id, cancellationToken);
    }

    public async Task LeaveAsync(Guid groupId, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        await RemoveMemberAsync(groupId, profile.Id, profile.Id, cancellationToken);
    }

    public async Task<GroupDetailsResponse> RemoveMemberAsync(
        Guid groupId,
        Guid playerProfileId,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        await RemoveMemberAsync(groupId, profile.Id, playerProfileId, cancellationToken);

        var group = await groupStore.GetByIdAsync(groupId, cancellationToken)
            ?? throw new InvalidOperationException("Group was not found.");

        return await ToDetailsResponseAsync(group, profile.Id, cancellationToken);
    }

    private async Task RemoveMemberAsync(
        Guid groupId,
        Guid requestingProfileId,
        Guid playerProfileId,
        CancellationToken cancellationToken)
    {
        var group = await groupStore.GetByIdAsync(groupId, cancellationToken)
            ?? throw new InvalidOperationException("Group was not found.");

        var member = group.RemoveMember(requestingProfileId, playerProfileId, DateTime.UtcNow);
        groupStore.RemoveMember(member);

        var games = await groupStore.ListGamesForGroupForUpdateAsync(group.Id, cancellationToken);
        foreach (var game in games.Where(game => game.Status is not (GameStatus.Completed or GameStatus.Cancelled)))
        {
            if (!game.HasParticipant(playerProfileId))
            {
                continue;
            }

            game.RemoveParticipant(game.HostProfileId, playerProfileId, DateTime.UtcNow);
        }

        await groupStore.SaveChangesAsync(cancellationToken);
    }

    private async Task AddMemberToGroupGamesAsync(
        Guid groupId,
        Guid playerProfileId,
        DateTime joinedAtUtc,
        CancellationToken cancellationToken)
    {
        var games = await groupStore.ListGamesForGroupForUpdateAsync(groupId, cancellationToken);
        foreach (var game in games.Where(game => game.Status is not (GameStatus.Completed or GameStatus.Cancelled)))
        {
            var participant = game.AddGroupParticipant(playerProfileId, joinedAtUtc, out var isNewParticipant);
            if (isNewParticipant)
            {
                await groupStore.AddGameParticipantAsync(participant, cancellationToken);
            }
        }
    }

    private async Task<PlayerProfile> GetCurrentProfileAsync(CancellationToken cancellationToken)
    {
        return await groupStore.GetProfileByApplicationUserIdAsync(
            currentUserService.UserId,
            cancellationToken)
            ?? throw new InvalidOperationException(
                "Create a player profile before using groups.");
    }

    private async Task<string> GenerateGroupJoinCodeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var joinCode = CreateJoinCode();
            if (!await groupStore.GroupJoinCodeExistsAsync(joinCode, cancellationToken))
            {
                return joinCode;
            }
        }

        throw new InvalidOperationException("Could not generate a unique group join code.");
    }

    private async Task<string> GenerateGameJoinCodeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var joinCode = CreateJoinCode();
            if (!await groupStore.GameJoinCodeExistsAsync(joinCode, cancellationToken))
            {
                return joinCode;
            }
        }

        throw new InvalidOperationException("Could not generate a unique game join code.");
    }

    private static string CreateJoinCode()
    {
        return string.Create(Group.JoinCodeLength, JoinCodeCharacters, (span, characters) =>
        {
            for (var index = 0; index < span.Length; index++)
            {
                span[index] = characters[RandomNumberGenerator.GetInt32(characters.Length)];
            }
        });
    }

    private static string NormalizeJoinCode(string joinCode)
    {
        if (string.IsNullOrWhiteSpace(joinCode))
        {
            throw new ArgumentException("Join code is required.", nameof(joinCode));
        }

        return joinCode.Trim().ToUpperInvariant();
    }

    private async Task<GroupDetailsResponse> ToDetailsResponseAsync(
        Group group,
        Guid currentProfileId,
        CancellationToken cancellationToken)
    {
        var memberProfileIds = group.Members
            .Select(member => member.PlayerProfileId)
            .Distinct()
            .ToList();
        var profiles = await groupStore.GetProfilesByIdsAsync(memberProfileIds, cancellationToken);
        var profileMap = profiles.ToDictionary(profile => profile.Id);
        var games = await groupStore.ListGamesForGroupAsync(group.Id, cancellationToken);

        return new GroupDetailsResponse(
            group.Id,
            group.OwnerProfileId,
            group.Name,
            group.Description,
            group.JoinCode,
            group.Members.Single(member => member.PlayerProfileId == currentProfileId).Role,
            group.CreatedAtUtc,
            group.UpdatedAtUtc,
            group.Members
                .OrderBy(member => member.Role)
                .ThenBy(member => profileMap[member.PlayerProfileId].DisplayName)
                .Select(member =>
                {
                    var profile = profileMap[member.PlayerProfileId];
                    return new GroupMemberResponse(
                        member.Id,
                        member.PlayerProfileId,
                        profile.DisplayName,
                        profile.Location,
                        member.Role,
                        member.JoinedAtUtc);
                })
                .ToList(),
            games
                .OrderBy(game => game.ScheduledStartUtc)
                .Select(game => ToGameSummaryResponse(game, group.Name))
                .ToList());
    }

    private static GroupSummaryResponse ToSummaryResponse(Group group, Guid currentProfileId)
    {
        return new GroupSummaryResponse(
            group.Id,
            group.Name,
            group.Description,
            group.JoinCode,
            group.Members.Single(member => member.PlayerProfileId == currentProfileId).Role,
            group.Members.Count);
    }

    private async Task<GameDetailsResponse> ToGameDetailsResponseAsync(
        Game game,
        string groupName,
        Guid currentProfileId,
        CancellationToken cancellationToken)
    {
        var profileIds = game.Participants
            .Select(participant => participant.PlayerProfileId)
            .Append(game.HostProfileId)
            .Distinct()
            .ToList();
        var profiles = await groupStore.GetProfilesByIdsAsync(profileIds, cancellationToken);
        var profileMap = profiles.ToDictionary(profile => profile.Id);

        return new GameDetailsResponse(
            game.Id,
            game.HostProfileId,
            game.GroupId,
            groupName,
            game.Title,
            game.Location,
            game.ScheduledStartUtc,
            game.Notes,
            game.MaxPlayers,
            game.JoinCode,
            game.Status,
            game.Visibility,
            game.StartedAtUtc,
            game.CompletedAtUtc,
            game.CreatedAtUtc,
            game.UpdatedAtUtc,
            game.JoinedParticipantCount,
            game.JoinedParticipantCount,
            game.IsFull,
            game.CanJoin,
            currentProfileId == game.HostProfileId,
            game.HasParticipant(currentProfileId),
            ToProfileResponse(profileMap[game.HostProfileId]),
            game.Participants
                .Where(participant => participant.Status != GameParticipantStatus.Removed)
                .OrderBy(participant => participant.JoinedAtUtc)
                .Select(participant =>
                {
                    var profile = profileMap[participant.PlayerProfileId];
                    return new GameParticipantResponse(
                        participant.Id,
                        participant.PlayerProfileId,
                        profile.DisplayName,
                        profile.Location,
                        participant.Status,
                        participant.JoinedAtUtc,
                        participant.UpdatedAtUtc);
                })
                .ToList(),
            null);
    }

    private static GameSummaryResponse ToGameSummaryResponse(Game game, string groupName)
    {
        return new GameSummaryResponse(
            game.Id,
            game.GroupId,
            groupName,
            game.Title,
            game.Location,
            game.ScheduledStartUtc,
            game.Status,
            game.Visibility,
            game.JoinedParticipantCount,
            game.JoinedParticipantCount,
            game.MaxPlayers,
            game.IsFull,
            game.CanJoin,
            null);
    }

    private static GameProfileResponse ToProfileResponse(PlayerProfile profile)
    {
        return new GameProfileResponse(profile.Id, profile.DisplayName);
    }
}
