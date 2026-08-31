using JAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class StripeMappingConfiguration : IEntityTypeConfiguration<StripeMapping>
{
    public void Configure(EntityTypeBuilder<StripeMapping> builder)
    {
        builder.Property(sm => sm.CustomerId).HasMaxLength(300);
    }
}
