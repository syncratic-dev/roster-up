using Microsoft.EntityFrameworkCore;
using VolleyballApp.Application.Groups;
using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Groups;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Infrastructure.Persistence;

public sealed class GroupStore(ApplicationDbContext dbContext) : IGroupStore
{
    public Task<PlayerProfile?> GetProfileByApplicationUserIdAsync(
        string applicationUserId,
        CancellationToken cancellationToken)
    {
        return dbContext.PlayerProfiles
            .SingleOrDefaultAsync(
                profile => profile.ApplicationUserId == applicationUserId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<PlayerProfile>> GetProfilesByIdsAsync(
        IReadOnlyCollection<Guid> profileIds,
        CancellationToken cancellationToken)
    {
        return await dbContext.PlayerProfiles
            .AsNoTracking()
            .Where(profile => profileIds.Contains(profile.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<Group?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return dbContext.Groups
            .Include(group => group.Members)
            .SingleOrDefaultAsync(group => group.Id == id, cancellationToken);
    }

    public Task<Group?> GetByJoinCodeAsync(string joinCode, CancellationToken cancellationToken)
    {
        return dbContext.Groups
            .Include(group => group.Members)
            .SingleOrDefaultAsync(group => group.JoinCode == joinCode, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Group>> ListForMemberAsync(
        Guid playerProfileId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Groups
            .AsNoTracking()
            .Include(group => group.Members)
            .Where(group => group.Members.Any(member => member.PlayerProfileId == playerProfileId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Game>> ListGamesForGroupAsync(
        Guid groupId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Games
            .AsNoTracking()
            .Include(game => game.Participants)
            .Include(game => game.Result)
                .ThenInclude(result => result!.ScoreLines)
            .Where(game => game.GroupId == groupId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Game>> ListGamesForGroupForUpdateAsync(
        Guid groupId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Games
            .Include(game => game.Participants)
            .Where(game => game.GroupId == groupId)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> GroupJoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken)
    {
        return dbContext.Groups
            .AnyAsync(group => group.JoinCode == joinCode, cancellationToken);
    }

    public Task<bool> GameJoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken)
    {
        return dbContext.Games
            .AnyAsync(game => game.JoinCode == joinCode, cancellationToken);
    }

    public async Task AddAsync(Group group, CancellationToken cancellationToken)
    {
        await dbContext.Groups.AddAsync(group, cancellationToken);
    }

    public async Task AddMemberAsync(GroupMember member, CancellationToken cancellationToken)
    {
        await dbContext.GroupMembers.AddAsync(member, cancellationToken);
    }

    public async Task AddGameAsync(Game game, CancellationToken cancellationToken)
    {
        await dbContext.Games.AddAsync(game, cancellationToken);
    }

    public async Task AddGameParticipantAsync(
        GameParticipant participant,
        CancellationToken cancellationToken)
    {
        await dbContext.GameParticipants.AddAsync(participant, cancellationToken);
    }

    public void RemoveMember(GroupMember member)
    {
        dbContext.GroupMembers.Remove(member);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
