using JAM.Domain.Abstractions;

namespace JAM.Domain.Stripe;

public class StripeMapping : AuditableEntity
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public Guid UserId { get; set; }

    public ICollection<StripeFeature> Features { get; set; } = [];
}
