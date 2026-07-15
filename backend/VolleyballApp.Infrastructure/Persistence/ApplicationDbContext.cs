using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Groups;
using VolleyballApp.Domain.Profiles;
using VolleyballApp.Infrastructure.Identity;

namespace VolleyballApp.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Game> Games => Set<Game>();

    public DbSet<GameParticipant> GameParticipants => Set<GameParticipant>();

    public DbSet<GameResult> GameResults => Set<GameResult>();

    public DbSet<GameScoreLine> GameScoreLines => Set<GameScoreLine>();

    public DbSet<Group> Groups => Set<Group>();

    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();

    public DbSet<PlayerProfile> PlayerProfiles => Set<PlayerProfile>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
