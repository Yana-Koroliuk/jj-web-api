namespace JAM.Application.Abstractions.Configuration;

public sealed class StripeOptions
{
    public const string SectionName = "Integrations:Stripe";

    public string PublishableKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string ReturnUrl { get; set; } = string.Empty;
}
