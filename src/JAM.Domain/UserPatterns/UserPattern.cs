using JAM.Domain.Abstractions;

namespace JAM.Domain.UserPatterns;

public class UserPattern : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? Category { get; set; }
    public UserPatternStatus Status { get; set; } = UserPatternStatus.Active;
    public int ConfidenceScore { get; set; }
    public DateTimeOffset FirstSeenOn { get; set; }
    public DateTimeOffset LastSeenOn { get; set; }
    public int EvidenceCount { get; set; }
    public string PatternKey { get; set; } = string.Empty;

    public ICollection<UserPatternEvidence> Evidence { get; set; } = [];
}
