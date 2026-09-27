using JAM.Domain.Abstractions;

namespace JAM.Domain.Stripe;

public class StripeFeature : AuditableEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
