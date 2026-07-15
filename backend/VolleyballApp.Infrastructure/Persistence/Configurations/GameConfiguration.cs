using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Groups;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Infrastructure.Persistence.Configurations;

public sealed class GameConfiguration : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> builder)
    {
        builder.ToTable("Games");

        builder.HasKey(game => game.Id);

        builder.Property(game => game.Id)
            .ValueGeneratedNever();

        builder.Property(game => game.Title)
            .IsRequired()
            .HasMaxLength(Game.TitleMaxLength);

        builder.Property(game => game.Location)
            .IsRequired()
            .HasMaxLength(Game.LocationMaxLength);

        builder.Property(game => game.Notes)
            .HasMaxLength(Game.NotesMaxLength);

        builder.Property(game => game.Visibility)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(32)
            .HasDefaultValue(GameVisibility.Public);

        builder.Property(game => game.JoinCode)
            .IsRequired()
            .HasMaxLength(Game.JoinCodeLength);

        builder.Property(game => game.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(game => game.CreatedAtUtc)
            .IsRequired();

        builder.Property(game => game.UpdatedAtUtc)
            .IsRequired();

        builder.HasIndex(game => game.GroupId);

        builder.HasIndex(game => game.JoinCode)
            .IsUnique();

        builder.HasOne<PlayerProfile>()
            .WithMany()
            .HasForeignKey(game => game.HostProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Group>()
            .WithMany()
            .HasForeignKey(game => game.GroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(game => game.Participants)
            .WithOne()
            .HasForeignKey(participant => participant.GameId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(game => game.Result)
            .WithOne()
            .HasForeignKey<GameResult>(result => result.GameId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(game => game.Participants)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
