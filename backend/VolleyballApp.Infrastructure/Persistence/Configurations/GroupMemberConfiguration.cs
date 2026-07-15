using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VolleyballApp.Domain.Groups;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Infrastructure.Persistence.Configurations;

public sealed class GroupMemberConfiguration : IEntityTypeConfiguration<GroupMember>
{
    public void Configure(EntityTypeBuilder<GroupMember> builder)
    {
        builder.ToTable("GroupMembers");

        builder.HasKey(member => member.Id);

        builder.Property(member => member.Id)
            .ValueGeneratedNever();

        builder.Property(member => member.Role)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(member => member.JoinedAtUtc)
            .IsRequired();

        builder.HasIndex(member => member.GroupId);

        builder.HasIndex(member => member.PlayerProfileId);

        builder.HasIndex(member => new
            {
                member.GroupId,
                member.PlayerProfileId
            })
            .IsUnique();

        builder.HasOne<PlayerProfile>()
            .WithMany()
            .HasForeignKey(member => member.PlayerProfileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
