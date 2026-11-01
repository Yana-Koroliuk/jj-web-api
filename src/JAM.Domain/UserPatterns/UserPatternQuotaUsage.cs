using JAM.Domain.Abstractions;

namespace JAM.Domain.UserPatterns;

public class UserPatternQuotaUsage : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
}
