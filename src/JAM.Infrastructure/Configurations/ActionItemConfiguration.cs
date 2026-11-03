using JAM.Domain.ActionItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class ActionItemConfiguration : IEntityTypeConfiguration<ActionItem>
{
    public void Configure(EntityTypeBuilder<ActionItem> builder)
    {
        builder.Property(x => x.Content).HasMaxLength(5000);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasOne(x => x.JournalItem)
            .WithMany(x => x.ActionItems)
            .HasForeignKey(x => x.JournalItemId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.AiAnalysis)
            .WithMany()
            .HasForeignKey(x => x.AiAnalysisId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new
        {
            x.UserId,
            x.AiAnalysisId,
            x.RecommendationIndex
        }).IsUnique();

        builder.HasIndex(x => new
        {
            x.UserId,
            x.JournalItemId
        });
    }
}
