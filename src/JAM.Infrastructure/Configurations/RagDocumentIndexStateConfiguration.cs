using JAM.Domain.Rag;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JAM.Infrastructure.Configurations;

public sealed class RagDocumentIndexStateConfiguration : IEntityTypeConfiguration<RagDocumentIndexState>
{
    public void Configure(EntityTypeBuilder<RagDocumentIndexState> builder)
    {
        builder.Property(x => x.DocumentKey).HasMaxLength(512);
        builder.Property(x => x.SourceKind).HasMaxLength(50);
        builder.Property(x => x.SourceId).HasMaxLength(100);
        builder.Property(x => x.ContentHash).HasMaxLength(128);
        builder.Property(x => x.EmbeddingModelName).HasMaxLength(100);

        builder.HasIndex(x => new { x.UserId, x.DocumentKey }).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.SourceKind, x.SourceId });
    }
}
