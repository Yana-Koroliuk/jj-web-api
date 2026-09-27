using JAM.Domain.Stripe;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class StripeFeatureConfiguration : IEntityTypeConfiguration<StripeFeature>
{
    public void Configure(EntityTypeBuilder<StripeFeature> builder)
    {
        builder.Property(t => t.Name).HasMaxLength(50);
    }
}
