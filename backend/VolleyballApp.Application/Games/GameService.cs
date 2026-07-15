using System.Security.Cryptography;
using VolleyballApp.Application.Common;
using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Application.Games;

public sealed class GameService(
    ICurrentUserService currentUserService,
    IGameStore gameStore)
{
    private const string JoinCodeCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async Task<GameDetailsResponse> CreateAsync(
        CreateGameRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var game = Game.Create(
            profile.Id,
            request.Title,
            request.Location,
            request.ScheduledStartUtc,
            request.Notes,
            request.MaxPlayers,
            request.Visibility,
            await GenerateJoinCodeAsync(cancellationToken),
            now);

        await gameStore.AddAsync(game, cancellationToken);
        await gameStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(game, profile.Id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<GameSummaryResponse>> ListAsync(
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var games = await gameStore.ListPublicOpenAsync(cancellationToken);

        return games
            .Where(game => !game.HasParticipant(profile.Id))
            .OrderBy(game => game.ScheduledStartUtc)
            .Select(game => ToSummaryResponse(game, null))
            .ToList();
    }

    public async Task<IReadOnlyCollection<GameSummaryResponse>> ListHostedAsync(
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var games = await gameStore.ListHostedAsync(profile.Id, cancellationToken);

        return games
            .OrderBy(game => game.ScheduledStartUtc)
            .Select(game => ToSummaryResponse(game, null))
            .ToList();
    }

    public async Task<IReadOnlyCollection<GameSummaryResponse>> ListJoinedAsync(
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var games = await gameStore.ListJoinedAsync(profile.Id, cancellationToken);

        return games
            .OrderBy(game => game.ScheduledStartUtc)
            .Select(game => ToSummaryResponse(game, null))
            .ToList();
    }

    public async Task<GameDetailsResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var game = await gameStore.GetByIdAsync(id, cancellationToken);
        if (game is null)
        {
            return null;
        }

        var currentProfileId = await GetCurrentProfileIdOrNullAsync(cancellationToken);
        if (!CanViewById(game, currentProfileId))
        {
            return null;
        }

        return await ToDetailsResponseAsync(game, currentProfileId, cancellationToken);
    }

    public async Task<GameDetailsResponse?> GetByJoinCodeAsync(
        string joinCode,
        CancellationToken cancellationToken)
    {
        var game = await gameStore.GetByJoinCodeAsync(NormalizeJoinCode(joinCode), cancellationToken);
        if (game is null)
        {
            return null;
        }

        var currentProfileId = await GetCurrentProfileIdOrNullAsync(cancellationToken);
        if (!CanViewByCode(game, currentProfileId))
        {
            return null;
        }

        return await ToDetailsResponseAsync(game, currentProfileId, cancellationToken);
    }

    public async Task<GameDetailsResponse> JoinByCodeAsync(
        JoinGameRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var joinCode = NormalizeJoinCode(request.JoinCode);
        var game = await gameStore.GetByJoinCodeAsync(joinCode, cancellationToken)
            ?? throw new InvalidOperationException("Game join code was not found.");

        if (game.Visibility == GameVisibility.Private && !CanViewById(game, profile.Id))
        {
            throw new InvalidOperationException("Game join code was not found.");
        }

        var participant = game.Join(profile.Id, DateTime.UtcNow, out var isNewParticipant);
        if (isNewParticipant)
        {
            await gameStore.AddParticipantAsync(participant, cancellationToken);
        }

        await gameStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(game, profile.Id, cancellationToken);
    }

    public async Task<GameDetailsResponse> JoinAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var game = await gameStore.GetByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Game was not found.");

        if (game.Visibility != GameVisibility.Public)
        {
            throw new InvalidOperationException("Game was not found.");
        }

        var participant = game.Join(profile.Id, DateTime.UtcNow, out var isNewParticipant);
        if (isNewParticipant)
        {
            await gameStore.AddParticipantAsync(participant, cancellationToken);
        }

        await gameStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(game, profile.Id, cancellationToken);
    }

    public async Task<GameDetailsResponse> LeaveAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var game = await gameStore.GetByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Game was not found.");

        if (!CanViewById(game, profile.Id))
        {
            throw new InvalidOperationException("Game was not found.");
        }

        if (game.GroupId is not null
            && await gameStore.IsGroupMemberAsync(game.GroupId.Value, profile.Id, cancellationToken))
        {
            throw new InvalidOperationException("Group members cannot leave individual group games. Leave the group or set attendance to not attending.");
        }

        game.Leave(profile.Id, DateTime.UtcNow);
        await gameStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(game, profile.Id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<GameParticipantResponse>?> ListParticipantsAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var game = await gameStore.GetByIdAsync(id, cancellationToken);
        if (game is null)
        {
            return null;
        }

        var currentProfileId = await GetCurrentProfileIdOrNullAsync(cancellationToken);
        if (!CanViewById(game, currentProfileId))
        {
            return null;
        }

        return await ToParticipantResponsesAsync(game, cancellationToken);
    }

    public Task<GameDetailsResponse> RemoveParticipantAsync(
        Guid id,
        Guid playerProfileId,
        CancellationToken cancellationToken)
    {
        return ApplyHostActionAsync(
            id,
            (game, profileId, now) => game.RemoveParticipant(profileId, playerProfileId, now),
            cancellationToken);
    }

    public Task<GameDetailsResponse> MarkParticipantNoShowAsync(
        Guid id,
        Guid playerProfileId,
        CancellationToken cancellationToken)
    {
        return ApplyHostActionAsync(
            id,
            (game, profileId, now) => game.MarkParticipantNoShow(profileId, playerProfileId, now),
            cancellationToken);
    }

    public async Task<GameDetailsResponse> SetAttendanceAsync(
        Guid id,
        SetGameAttendanceRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var game = await gameStore.GetByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Game was not found.");

        if (!CanViewById(game, profile.Id))
        {
            throw new InvalidOperationException("Game was not found.");
        }

        game.SetAttendance(profile.Id, request.Status, DateTime.UtcNow);
        await gameStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(game, profile.Id, cancellationToken);
    }

    public async Task<GameDetailsResponse> UpdateAsync(
        Guid id,
        UpdateGameRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var game = await gameStore.GetByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Game was not found.");

        game.Update(
            profile.Id,
            request.Title,
            request.Location,
            request.ScheduledStartUtc,
            request.Notes,
            request.MaxPlayers,
            request.Visibility,
            DateTime.UtcNow);

        await gameStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(game, profile.Id, cancellationToken);
    }

    public Task<GameDetailsResponse> LockAsync(Guid id, CancellationToken cancellationToken)
    {
        return ApplyHostActionAsync(id, (game, profileId, now) => game.Lock(profileId, now), cancellationToken);
    }

    public Task<GameDetailsResponse> UnlockAsync(Guid id, CancellationToken cancellationToken)
    {
        return ApplyHostActionAsync(id, (game, profileId, now) => game.Unlock(profileId, now), cancellationToken);
    }

    public Task<GameDetailsResponse> StartAsync(Guid id, CancellationToken cancellationToken)
    {
        return ApplyHostActionAsync(id, (game, profileId, now) => game.Start(profileId, now), cancellationToken);
    }

    public async Task<GameDetailsResponse> CompleteAsync(
        Guid id,
        CompleteGameRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var game = await gameStore.GetByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Game was not found.");

        game.Complete(
            profile.Id,
            request.ScoreLines
                .Select(line => new GameScoreLineInput(
                    line.TeamId,
                    line.DisplayLabel,
                    line.Score,
                    line.Result,
                    line.SortOrder))
                .ToList(),
            DateTime.UtcNow);

        await gameStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(game, profile.Id, cancellationToken);
    }

    public Task<GameDetailsResponse> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        return ApplyHostActionAsync(id, (game, profileId, now) => game.Cancel(profileId, now), cancellationToken);
    }

    public async Task<GameDetailsResponse> RecycleJoinCodeAsync(Guid id, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var game = await gameStore.GetByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Game was not found.");

        game.RecycleJoinCode(
            profile.Id,
            await GenerateJoinCodeAsync(cancellationToken),
            DateTime.UtcNow);
        await gameStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(game, profile.Id, cancellationToken);
    }

    private async Task<GameDetailsResponse> ApplyHostActionAsync(
        Guid id,
        Action<Game, Guid, DateTime> action,
        CancellationToken cancellationToken)
    {
        var profile = await GetCurrentProfileAsync(cancellationToken);
        var game = await gameStore.GetByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Game was not found.");

        action(game, profile.Id, DateTime.UtcNow);
        await gameStore.SaveChangesAsync(cancellationToken);

        return await ToDetailsResponseAsync(game, profile.Id, cancellationToken);
    }

    private async Task<PlayerProfile> GetCurrentProfileAsync(CancellationToken cancellationToken)
    {
        return await gameStore.GetProfileByApplicationUserIdAsync(
            currentUserService.UserId,
            cancellationToken)
            ?? throw new InvalidOperationException(
                "Create a player profile before using games.");
    }

    private async Task<Guid?> GetCurrentProfileIdOrNullAsync(CancellationToken cancellationToken)
    {
        var profile = await gameStore.GetProfileByApplicationUserIdAsync(
            currentUserService.UserId,
            cancellationToken);

        return profile?.Id;
    }

    private async Task<string> GenerateJoinCodeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var joinCode = CreateJoinCode();
            if (!await gameStore.JoinCodeExistsAsync(joinCode, cancellationToken))
            {
                return joinCode;
            }
        }

        throw new InvalidOperationException("Could not generate a unique join code.");
    }

    private static string CreateJoinCode()
    {
        return string.Create(Game.JoinCodeLength, JoinCodeCharacters, (span, characters) =>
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

    private static bool CanViewById(Game game, Guid? currentProfileId)
    {
        if (game.Visibility == GameVisibility.Public)
        {
            return true;
        }

        return currentProfileId is not null
            && (game.HostProfileId == currentProfileId || game.HasJoinedOrNoShowParticipant(currentProfileId.Value));
    }

    private static bool CanViewByCode(Game game, Guid? currentProfileId)
    {
        return game.Visibility is GameVisibility.Public or GameVisibility.Unlisted
            || CanViewById(game, currentProfileId);
    }

    private async Task<GameDetailsResponse> ToDetailsResponseAsync(
        Game game,
        Guid? currentProfileId,
        CancellationToken cancellationToken)
    {
        var profileIds = game.Participants
            .Select(participant => participant.PlayerProfileId)
            .Append(game.HostProfileId)
            .Distinct()
            .ToList();
        var profiles = await gameStore.GetProfilesByIdsAsync(profileIds, cancellationToken);
        var groupNames = game.GroupId is null
            ? new Dictionary<Guid, string>()
            : await gameStore.GetGroupNamesByIdsAsync([game.GroupId.Value], cancellationToken);
        var profileMap = profiles.ToDictionary(profile => profile.Id);
        var host = ToProfileResponse(profileMap[game.HostProfileId]);
        var participants = ToParticipantResponses(game, profileMap);

        return new GameDetailsResponse(
            game.Id,
            game.HostProfileId,
            game.GroupId,
            game.GroupId is null ? null : groupNames.GetValueOrDefault(game.GroupId.Value),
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
            currentProfileId is not null && game.HasParticipant(currentProfileId.Value),
            host,
            participants,
            ToResultResponse(game.Result));
    }

    private static GameSummaryResponse ToSummaryResponse(Game game, string? groupName)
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
            ToResultResponse(game.Result));
    }

    private static GameProfileResponse ToProfileResponse(PlayerProfile profile)
    {
        return new GameProfileResponse(profile.Id, profile.DisplayName);
    }

    private async Task<IReadOnlyCollection<GameParticipantResponse>> ToParticipantResponsesAsync(
        Game game,
        CancellationToken cancellationToken)
    {
        var profileIds = game.Participants
            .Select(participant => participant.PlayerProfileId)
            .Distinct()
            .ToList();
        var profiles = await gameStore.GetProfilesByIdsAsync(profileIds, cancellationToken);
        var profileMap = profiles.ToDictionary(profile => profile.Id);

        return ToParticipantResponses(game, profileMap);
    }

    private static IReadOnlyCollection<GameParticipantResponse> ToParticipantResponses(
        Game game,
        IReadOnlyDictionary<Guid, PlayerProfile> profileMap)
    {
        return game.Participants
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
            .ToList();
    }

    private static GameResultResponse? ToResultResponse(GameResult? result)
    {
        if (result is null)
        {
            return null;
        }

        return new GameResultResponse(
            result.Id,
            result.RecordedByProfileId,
            result.CreatedAtUtc,
            result.ScoreLines
                .OrderBy(line => line.SortOrder)
                .Select(line => new GameScoreLineResponse(
                    line.Id,
                    line.TeamId,
                    line.DisplayLabel,
                    line.Score,
                    line.Result,
                    line.SortOrder))
                .ToList());
    }
}
