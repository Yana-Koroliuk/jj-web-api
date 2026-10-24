using JAM.Domain.Abstractions;
using JAM.Domain.AiAnalyses;

namespace JAM.Domain.AiPersonas;

public class AiPersona : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Characteristics { get; set; }
    public string? VoiceProfile { get; set; }
    public string AvatarSource { get; set; } = string.Empty;
    public int AdoptionCount { get; set; }
    public AiPersonaType Type { get; set; } = AiPersonaType.Custom;
    public AiPersonaVisibility Visibility { get; set; } = AiPersonaVisibility.Private;
    public EntityStatus Status { get; set; } = EntityStatus.Active;

    public ICollection<AiAnalysis> AiAnalyses { get; set; } = [];
}
