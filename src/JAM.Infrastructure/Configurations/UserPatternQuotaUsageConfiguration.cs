using JAM.Domain.UserPatterns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class UserPatternQuotaUsageConfiguration : IEntityTypeConfiguration<UserPatternQuotaUsage>
{
    public void Configure(EntityTypeBuilder<UserPatternQuotaUsage> builder)
    {
        builder.HasIndex(x => new { x.UserId, x.CreatedOn });
    }
}
