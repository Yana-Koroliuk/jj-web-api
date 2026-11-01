using JAM.Domain.UserPatterns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class UserPatternConfiguration : IEntityTypeConfiguration<UserPattern>
{
    public void Configure(EntityTypeBuilder<UserPattern> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.Summary).HasMaxLength(2000);
        builder.Property(x => x.Category).HasMaxLength(100);
        builder.Property(x => x.PatternKey).HasMaxLength(200);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.HasIndex(x => new
        {
            x.UserId,
            x.Status,
            x.LastSeenOn
        });

        builder.HasIndex(x => new
        {
            x.UserId,
            x.PatternKey
        })
            .HasFilter("[Status] <> 'Archived'")
            .IsUnique();
    }
}
