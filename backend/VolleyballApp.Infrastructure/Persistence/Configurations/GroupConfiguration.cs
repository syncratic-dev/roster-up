using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VolleyballApp.Domain.Groups;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Infrastructure.Persistence.Configurations;

public sealed class GroupConfiguration : IEntityTypeConfiguration<Group>
{
    public void Configure(EntityTypeBuilder<Group> builder)
    {
        builder.ToTable("Groups");

        builder.HasKey(group => group.Id);

        builder.Property(group => group.Id)
            .ValueGeneratedNever();

        builder.Property(group => group.Name)
            .IsRequired()
            .HasMaxLength(Group.NameMaxLength);

        builder.Property(group => group.Description)
            .HasMaxLength(Group.DescriptionMaxLength);

        builder.Property(group => group.JoinCode)
            .IsRequired()
            .HasMaxLength(Group.JoinCodeLength);

        builder.Property(group => group.CreatedAtUtc)
            .IsRequired();

        builder.Property(group => group.UpdatedAtUtc)
            .IsRequired();

        builder.HasIndex(group => group.JoinCode)
            .IsUnique();

        builder.HasIndex(group => group.OwnerProfileId);

        builder.HasOne<PlayerProfile>()
            .WithMany()
            .HasForeignKey(group => group.OwnerProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(group => group.Members)
            .WithOne()
            .HasForeignKey(member => member.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(group => group.Members)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
