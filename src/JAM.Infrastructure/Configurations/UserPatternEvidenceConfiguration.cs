using JAM.Domain.UserPatterns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class UserPatternEvidenceConfiguration : IEntityTypeConfiguration<UserPatternEvidence>
{
    public void Configure(EntityTypeBuilder<UserPatternEvidence> builder)
    {
        builder.Property(x => x.Excerpt).HasMaxLength(1000);

        builder.Property(x => x.SignalType)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.HasOne(x => x.UserPattern)
            .WithMany(x => x.Evidence)
            .HasForeignKey(x => x.UserPatternId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.JournalItem)
            .WithMany()
            .HasForeignKey(x => x.JournalItemId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => new
        {
            x.UserPatternId,
            x.JournalItemId
        })
            .HasFilter("[JournalItemId] IS NOT NULL")
            .IsUnique();

        builder.HasIndex(x => new
        {
            x.UserPatternId,
            x.CreatedOn
        });
    }
}
