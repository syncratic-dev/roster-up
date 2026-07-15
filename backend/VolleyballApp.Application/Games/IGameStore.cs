using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Application.Games;

public interface IGameStore
{
    Task<PlayerProfile?> GetProfileByApplicationUserIdAsync(
        string applicationUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<PlayerProfile>> GetProfilesByIdsAsync(
        IReadOnlyCollection<Guid> profileIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, string>> GetGroupNamesByIdsAsync(
        IReadOnlyCollection<Guid> groupIds,
        CancellationToken cancellationToken);

    Task<Game?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Game?> GetByJoinCodeAsync(string joinCode, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Game>> ListPublicOpenAsync(CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Game>> ListHostedAsync(Guid hostProfileId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Game>> ListJoinedAsync(Guid playerProfileId, CancellationToken cancellationToken);

    Task<bool> IsGroupMemberAsync(
        Guid groupId,
        Guid playerProfileId,
        CancellationToken cancellationToken);

    Task<bool> JoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken);

    Task AddAsync(Game game, CancellationToken cancellationToken);

    Task AddParticipantAsync(GameParticipant participant, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
