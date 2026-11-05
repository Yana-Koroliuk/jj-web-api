using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;

namespace JAM.Domain.AiAnalyses;

public class AiAnalysis : AuditableEntity
{
    public int Id { get; set; }
    public int JournalItemId { get; set; }
    public int AiPersonaId { get; set; }
    public Guid UserId { get; set; }
    public AiAnalysisResultStatus ResultStatus { get; set; }
    public string ResultJson { get; set; } = string.Empty;
    public string Snapshot { get; set; } = string.Empty;
    public bool IsFavorite { get; set; }

    public JournalItem JournalItem { get; set; } = null!;
    public AiPersona AiPersona { get; set; } = null!;
}
