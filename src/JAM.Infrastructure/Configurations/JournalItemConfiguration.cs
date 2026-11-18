using JAM.Domain.JournalItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class JournalItemConfiguration : IEntityTypeConfiguration<JournalItem>
{
    public void Configure(EntityTypeBuilder<JournalItem> builder)
    {
        builder.Property(ji => ji.ContentPlain).HasMaxLength(5000);

        builder.Property(ji => ji.ContentJson).HasColumnType("nvarchar(max)");

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_JournalItem_Mood", "[Mood] IS NULL OR ([Mood] >= 0 AND [Mood] <= 5)");
        });

        builder.HasOne(ji => ji.Journal)
            .WithMany(j => j.JournalItems)
            .HasForeignKey(ji => ji.JournalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(ji => new { ji.UserId, ji.CreatedOn });
    }
}
