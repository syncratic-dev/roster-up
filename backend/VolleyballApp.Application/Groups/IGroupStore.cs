using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Groups;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Application.Groups;

public interface IGroupStore
{
    Task<PlayerProfile?> GetProfileByApplicationUserIdAsync(
        string applicationUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<PlayerProfile>> GetProfilesByIdsAsync(
        IReadOnlyCollection<Guid> profileIds,
        CancellationToken cancellationToken);

    Task<Group?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Group?> GetByJoinCodeAsync(string joinCode, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Group>> ListForMemberAsync(
        Guid playerProfileId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Game>> ListGamesForGroupAsync(
        Guid groupId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Game>> ListGamesForGroupForUpdateAsync(
        Guid groupId,
        CancellationToken cancellationToken);

    Task<bool> GroupJoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken);

    Task<bool> GameJoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken);

    Task AddAsync(Group group, CancellationToken cancellationToken);

    Task AddMemberAsync(GroupMember member, CancellationToken cancellationToken);

    Task AddGameAsync(Game game, CancellationToken cancellationToken);

    Task AddGameParticipantAsync(GameParticipant participant, CancellationToken cancellationToken);

    void RemoveMember(GroupMember member);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
