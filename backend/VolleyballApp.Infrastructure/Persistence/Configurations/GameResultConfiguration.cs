using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Infrastructure.Persistence.Configurations;

public sealed class GameResultConfiguration : IEntityTypeConfiguration<GameResult>
{
    public void Configure(EntityTypeBuilder<GameResult> builder)
    {
        builder.ToTable("GameResults");

        builder.HasKey(result => result.Id);

        builder.Property(result => result.Id)
            .ValueGeneratedNever();

        builder.Property(result => result.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(result => result.GameId)
            .IsUnique();

        builder.HasOne<PlayerProfile>()
            .WithMany()
            .HasForeignKey(result => result.RecordedByProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(result => result.ScoreLines)
            .WithOne()
            .HasForeignKey(scoreLine => scoreLine.GameResultId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(result => result.ScoreLines)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
