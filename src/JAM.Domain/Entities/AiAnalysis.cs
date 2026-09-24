using JAM.Domain.Entities.Abstractions;

namespace JAM.Domain.Entities;

public class AiAnalysis : AuditableEntity
{
    public int Id { get; set; }
    public int JournalItemId { get; set; }
    public int AiPersonaId { get; set; }
    public Guid UserId { get; set; }
    public string Insights { get; set; } = string.Empty;
    public string Snapshot { get; set; } = string.Empty;
    public bool IsFavorite { get; set; }

    public JournalItem JournalItem { get; set; } = null!;
    public AiPersona AiPersona { get; set; } = null!;
}
