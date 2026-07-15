using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Infrastructure.Persistence.Configurations;

public sealed class GameParticipantConfiguration : IEntityTypeConfiguration<GameParticipant>
{
    public void Configure(EntityTypeBuilder<GameParticipant> builder)
    {
        builder.ToTable("GameParticipants");

        builder.HasKey(participant => participant.Id);

        builder.Property(participant => participant.Id)
            .ValueGeneratedNever();

        builder.Property(participant => participant.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(participant => participant.JoinedAtUtc)
            .IsRequired();

        builder.Property(participant => participant.UpdatedAtUtc)
            .IsRequired();

        builder.HasIndex(participant => participant.GameId);

        builder.HasIndex(participant => participant.PlayerProfileId);

        builder.HasIndex(participant => new
            {
                participant.GameId,
                participant.PlayerProfileId
            })
            .IsUnique();

        builder.HasOne<PlayerProfile>()
            .WithMany()
            .HasForeignKey(participant => participant.PlayerProfileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
