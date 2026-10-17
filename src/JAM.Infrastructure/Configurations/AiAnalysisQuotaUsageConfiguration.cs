using JAM.Domain.AiAnalyses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class AiAnalysisQuotaUsageConfiguration : IEntityTypeConfiguration<AiAnalysisQuotaUsage>
{
    public void Configure(EntityTypeBuilder<AiAnalysisQuotaUsage> builder)
    {
        builder.HasIndex(x => new { x.UserId, x.CreatedOn });
    }
}
