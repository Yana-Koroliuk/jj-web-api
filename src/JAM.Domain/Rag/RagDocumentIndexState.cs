using JAM.Domain.Abstractions;

namespace JAM.Domain.Rag;

public class RagDocumentIndexState : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string DocumentKey { get; set; } = string.Empty;
    public string SourceKind { get; set; } = string.Empty;
    public string SourceId { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public string EmbeddingModelName { get; set; } = string.Empty;
    public int EmbeddingDimensions { get; set; }
    public DateTimeOffset LastIndexedOn { get; set; }
}
