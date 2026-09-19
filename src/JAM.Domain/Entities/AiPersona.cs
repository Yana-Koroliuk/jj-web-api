using JAM.Domain.Entities.Abstractions;

namespace JAM.Domain.Entities;

public class AiPersona : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Characteristics { get; set; }
    public EntityStatus Status { get; set; } = EntityStatus.Active;

    public ICollection<AiAnalysis> AiAnalyses { get; set; } = [];
}
