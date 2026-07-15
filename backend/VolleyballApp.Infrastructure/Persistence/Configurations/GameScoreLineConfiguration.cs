using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VolleyballApp.Domain.Games;

namespace VolleyballApp.Infrastructure.Persistence.Configurations;

public sealed class GameScoreLineConfiguration : IEntityTypeConfiguration<GameScoreLine>
{
    public void Configure(EntityTypeBuilder<GameScoreLine> builder)
    {
        builder.ToTable("GameScoreLines");

        builder.HasKey(scoreLine => scoreLine.Id);

        builder.Property(scoreLine => scoreLine.Id)
            .ValueGeneratedNever();

        builder.Property(scoreLine => scoreLine.DisplayLabel)
            .IsRequired()
            .HasMaxLength(GameScoreLine.DisplayLabelMaxLength);

        builder.Property(scoreLine => scoreLine.Score)
            .IsRequired();

        builder.Property(scoreLine => scoreLine.Result)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(scoreLine => scoreLine.SortOrder)
            .IsRequired();
    }
}
