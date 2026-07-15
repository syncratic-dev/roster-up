using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Infrastructure.Persistence.Configurations;

public sealed class PlayerProfileConfiguration : IEntityTypeConfiguration<PlayerProfile>
{
    public void Configure(EntityTypeBuilder<PlayerProfile> builder)
    {
        builder.ToTable("PlayerProfiles");

        builder.HasKey(profile => profile.Id);

        builder.Property(profile => profile.Id)
            .ValueGeneratedNever();

        builder.Property(profile => profile.ApplicationUserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(profile => profile.DisplayName)
            .IsRequired()
            .HasMaxLength(PlayerProfile.DisplayNameMaxLength);

        builder.Property(profile => profile.Location)
            .HasMaxLength(PlayerProfile.LocationMaxLength);

        builder.Property(profile => profile.Bio)
            .HasMaxLength(PlayerProfile.BioMaxLength);

        builder.Property(profile => profile.CreatedAtUtc)
            .IsRequired();

        builder.Property(profile => profile.UpdatedAtUtc)
            .IsRequired();

        builder.HasIndex(profile => profile.ApplicationUserId)
            .IsUnique();
    }
}
