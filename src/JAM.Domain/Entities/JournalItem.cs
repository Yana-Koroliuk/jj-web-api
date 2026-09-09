using JAM.Domain.Entities.Abstractions;

namespace JAM.Domain.Entities;

public class JournalItem : AuditableEntity
{
    public int Id { get; set; }
    public int JournalId { get; set; }
    public Guid UserId { get; set; }
    public string ContentPlain { get; set; } = string.Empty;
    public string ContentJson { get; set; } = string.Empty;
    public int? Mood { get; set; }

    public Journal Journal { get; set; } = null!;
    public ICollection<Tag> Tags { get; set; } = [];
    public ICollection<AiAnalysis> AiAnalyses { get; set; } = [];
}
