using JAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class AiPersonaConfiguration : IEntityTypeConfiguration<AiPersona>
{
    public void Configure(EntityTypeBuilder<AiPersona> builder)
    {
        builder.Property(p => p.Name).HasMaxLength(100);

        builder.Property(p => p.Description).HasMaxLength(500);

        builder.Property(p => p.Characteristics).HasMaxLength(200);

        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
    }
}
