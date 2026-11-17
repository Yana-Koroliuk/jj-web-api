namespace JAM.Application.Abstractions.Configuration;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public bool Enabled { get; set; } = true;
    public TokenBucketRateLimitOptions AiWrite { get; set; } = new();
    public FixedWindowRateLimitOptions BillingWrite { get; set; } = new();
}

public sealed class TokenBucketRateLimitOptions
{
    public int PermitLimit { get; set; }
    public int ReplenishmentPeriodSeconds { get; set; }
}

public sealed class FixedWindowRateLimitOptions
{
    public int PermitLimit { get; set; }
    public int WindowSeconds { get; set; }
}
