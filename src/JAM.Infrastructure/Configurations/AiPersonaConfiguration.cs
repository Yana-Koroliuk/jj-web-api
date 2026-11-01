using JAM.Domain.AiPersonas;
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

        builder.Property(p => p.VoiceProfile).HasMaxLength(1000);

        builder.Property(p => p.AvatarSource).HasMaxLength(1024);

        builder.Property(p => p.AdoptionCount).HasDefaultValue(0);

        builder.Property(p => p.Type).HasConversion<string>().HasMaxLength(20);

        builder.Property(p => p.Visibility).HasConversion<string>().HasMaxLength(20);

        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
    }
}
