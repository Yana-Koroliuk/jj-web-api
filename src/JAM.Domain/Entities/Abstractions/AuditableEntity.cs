using System.ComponentModel.DataAnnotations;

namespace JAM.Domain.Entities.Abstractions;

public abstract class AuditableEntity
{
    public DateTime CreatedOn { get; set; }

    [MaxLength(100)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime? ModifiedOn { get; set; }

    [MaxLength(100)]
    public string? ModifiedBy { get; set; }
}
