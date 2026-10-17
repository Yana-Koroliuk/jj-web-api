using JAM.Domain.Abstractions;

namespace JAM.Domain.AiAnalyses;

public class AiAnalysisQuotaUsage : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
}
