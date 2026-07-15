using Microsoft.EntityFrameworkCore;
using VolleyballApp.Application.Profiles;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Infrastructure.Persistence;

public sealed class PlayerProfileStore(ApplicationDbContext dbContext) : IPlayerProfileStore
{
    public Task<PlayerProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return dbContext.PlayerProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(profile => profile.Id == id, cancellationToken);
    }

    public Task<PlayerProfile?> GetByApplicationUserIdAsync(
        string applicationUserId,
        CancellationToken cancellationToken)
    {
        return dbContext.PlayerProfiles
            .SingleOrDefaultAsync(
                profile => profile.ApplicationUserId == applicationUserId,
                cancellationToken);
    }

    public async Task AddAsync(PlayerProfile profile, CancellationToken cancellationToken)
    {
        await dbContext.PlayerProfiles.AddAsync(profile, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
