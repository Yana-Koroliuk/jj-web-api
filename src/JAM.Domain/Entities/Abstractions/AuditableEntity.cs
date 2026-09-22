using System.ComponentModel.DataAnnotations;

namespace JAM.Domain.Entities.Abstractions;

public abstract class AuditableEntity
{
    public DateTimeOffset CreatedOn { get; set; }

    [MaxLength(100)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTimeOffset? ModifiedOn { get; set; }

    [MaxLength(100)]
    public string? ModifiedBy { get; set; }
}
