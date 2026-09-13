using JAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.Property(t => t.Name).HasMaxLength(30);

        builder.Property(t => t.Color).HasMaxLength(7);

        builder.Property(t => t.NormalizedName)
            .HasComputedColumnSql("UPPER(LTRIM(RTRIM([Name])))", stored: true);

        builder.HasIndex(t => new { t.UserId, t.NormalizedName }).IsUnique();
    }
}
