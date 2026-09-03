using JAM.Domain.Entities.Abstractions;

namespace JAM.Domain.Entities;

public class StripeMapping : AuditableEntity
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public Guid UserId { get; set; }

    public ICollection<Feature> Features { get; set; } = [];
}
