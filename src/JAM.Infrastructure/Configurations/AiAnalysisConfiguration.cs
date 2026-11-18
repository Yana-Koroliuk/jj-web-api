using JAM.Domain.AiAnalyses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class AiAnalysisConfiguration : IEntityTypeConfiguration<AiAnalysis>
{
    public void Configure(EntityTypeBuilder<AiAnalysis> builder)
    {
        builder.ToTable("AiAnalyses", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint("CK_AiAnalyses_ResultJson_IsJson", "ISJSON([ResultJson]) = 1");
        });

        builder.Property(p => p.ResultStatus)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(p => p.ResultJson).HasMaxLength(20000);

        builder.Property(p => p.Snapshot).HasMaxLength(5000);

        builder.HasIndex(p => p.JournalItemId);

        builder.HasIndex(p => new { p.JournalItemId, p.UserId })
            .HasFilter("[IsFavorite] = 1")
            .IsUnique();

        builder.HasOne(p => p.JournalItem)
            .WithMany(j => j.AiAnalyses)
            .HasForeignKey(p => p.JournalItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.AiPersona)
            .WithMany(a => a.AiAnalyses)
            .HasForeignKey(p => p.AiPersonaId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasIndex(p => new { p.UserId, p.CreatedOn });
    }
}
