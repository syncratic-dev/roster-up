using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Application.Profiles;

public interface IPlayerProfileStore
{
    Task<PlayerProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PlayerProfile?> GetByApplicationUserIdAsync(
        string applicationUserId,
        CancellationToken cancellationToken);

    Task AddAsync(PlayerProfile profile, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
