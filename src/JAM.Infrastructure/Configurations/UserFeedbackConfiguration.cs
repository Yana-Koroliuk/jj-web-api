using JAM.Domain.Feedback;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public class UserFeedbackConfiguration : IEntityTypeConfiguration<UserFeedback>
{
    public void Configure(EntityTypeBuilder<UserFeedback> builder)
    {
        builder.Property(x => x.Email).HasMaxLength(320);

        builder.Property(x => x.Category)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Message).HasMaxLength(2000);
    }
}
