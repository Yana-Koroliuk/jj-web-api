using JAM.Domain.Journals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class JournalConfiguration : IEntityTypeConfiguration<Journal>
{
    public void Configure(EntityTypeBuilder<Journal> builder)
    {
        builder.Property(j => j.Name).HasMaxLength(100);

        builder.Property(p => p.Description).HasMaxLength(500);

        builder.Property(j => j.Color).HasMaxLength(7);

        builder.Property(j => j.Status).HasConversion<string>().HasMaxLength(20);
    }
}
