using JAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class JournalItemConfiguration : IEntityTypeConfiguration<JournalItem>
{
    public void Configure(EntityTypeBuilder<JournalItem> builder)
    {
        builder.Property(ji => ji.Content).HasMaxLength(5000);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_JournalItem_Mood", "[Mood] IS NULL OR ([Mood] >= 0 AND [Mood] <= 10)");
        });

        builder.HasOne(ji => ji.Journal)
            .WithMany(j => j.JournalItems)
            .HasForeignKey(ji => ji.JournalId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
