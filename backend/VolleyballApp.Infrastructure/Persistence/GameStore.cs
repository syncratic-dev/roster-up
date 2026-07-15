using Microsoft.EntityFrameworkCore;
using VolleyballApp.Application.Games;
using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Infrastructure.Persistence;

public sealed class GameStore(ApplicationDbContext dbContext) : IGameStore
{
    private static readonly GameParticipantStatus[] JoinedListStatuses =
    [
        GameParticipantStatus.Joined,
        GameParticipantStatus.Attending,
        GameParticipantStatus.NotAttending
    ];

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

    public async Task<IReadOnlyDictionary<Guid, string>> GetGroupNamesByIdsAsync(
        IReadOnlyCollection<Guid> groupIds,
        CancellationToken cancellationToken)
    {
        return await dbContext.Groups
            .AsNoTracking()
            .Where(group => groupIds.Contains(group.Id))
            .ToDictionaryAsync(group => group.Id, group => group.Name, cancellationToken);
    }

    public Task<Game?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return dbContext.Games
            .Include(game => game.Participants)
            .Include(game => game.Result)
                .ThenInclude(result => result!.ScoreLines)
            .SingleOrDefaultAsync(game => game.Id == id, cancellationToken);
    }

    public Task<Game?> GetByJoinCodeAsync(string joinCode, CancellationToken cancellationToken)
    {
        return dbContext.Games
            .Include(game => game.Participants)
            .Include(game => game.Result)
                .ThenInclude(result => result!.ScoreLines)
            .SingleOrDefaultAsync(game => game.JoinCode == joinCode, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Game>> ListPublicOpenAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Games
            .AsNoTracking()
            .Include(game => game.Participants)
            .Include(game => game.Result)
                .ThenInclude(result => result!.ScoreLines)
            .Where(game => game.Visibility == GameVisibility.Public && game.Status == GameStatus.Open)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Game>> ListHostedAsync(
        Guid hostProfileId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Games
            .AsNoTracking()
            .Include(game => game.Participants)
            .Include(game => game.Result)
                .ThenInclude(result => result!.ScoreLines)
            .Where(game => game.HostProfileId == hostProfileId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Game>> ListJoinedAsync(
        Guid playerProfileId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Games
            .AsNoTracking()
            .Include(game => game.Participants)
            .Include(game => game.Result)
                .ThenInclude(result => result!.ScoreLines)
            .Where(game => game.HostProfileId != playerProfileId
                && game.Participants.Any(participant =>
                    participant.PlayerProfileId == playerProfileId
                        && JoinedListStatuses.Contains(participant.Status)))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> JoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken)
    {
        return dbContext.Games
            .AnyAsync(game => game.JoinCode == joinCode, cancellationToken);
    }

    public Task<bool> IsGroupMemberAsync(
        Guid groupId,
        Guid playerProfileId,
        CancellationToken cancellationToken)
    {
        return dbContext.GroupMembers.AnyAsync(
            member => member.GroupId == groupId && member.PlayerProfileId == playerProfileId,
            cancellationToken);
    }

    public async Task AddAsync(Game game, CancellationToken cancellationToken)
    {
        await dbContext.Games.AddAsync(game, cancellationToken);
    }

    public async Task AddParticipantAsync(
        GameParticipant participant,
        CancellationToken cancellationToken)
    {
        await dbContext.GameParticipants.AddAsync(participant, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
