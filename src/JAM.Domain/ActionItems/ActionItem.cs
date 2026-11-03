using JAM.Domain.Abstractions;
using JAM.Domain.AiAnalyses;
using JAM.Domain.JournalItems;

namespace JAM.Domain.ActionItems;

public class ActionItem : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public int JournalItemId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public EntityStatus Status { get; set; } = EntityStatus.Active;
    public int AiAnalysisId { get; set; }
    public int RecommendationIndex { get; set; }

    public JournalItem JournalItem { get; set; } = null!;
    public AiAnalysis AiAnalysis { get; set; } = null!;
}
