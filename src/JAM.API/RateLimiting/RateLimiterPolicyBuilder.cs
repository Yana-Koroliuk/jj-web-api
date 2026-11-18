using JAM.Application.Abstractions.Configuration;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace JAM.API.RateLimiting;

internal static class RateLimiterPolicyBuilder
{
    internal static void ConfigureDisabled(RateLimiterOptions options)
    {
        options.AddPolicy<string>(RateLimitingPolicyNames.AiWrite, _ => RateLimitPartition.GetNoLimiter(RateLimitingPolicyNames.AiWrite));
        options.AddPolicy<string>(RateLimitingPolicyNames.BillingWrite, _ => RateLimitPartition.GetNoLimiter(RateLimitingPolicyNames.BillingWrite));
    }

    internal static void ConfigureEnabled(RateLimiterOptions options, RateLimitingOptions rateLimitingOptions)
    {
        options.AddPolicy<string>(
            RateLimitingPolicyNames.AiWrite,
            context =>
            {
                var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return RateLimitPartition.GetNoLimiter("anonymous");
                }

                return RateLimitPartition.GetTokenBucketLimiter(
                    $"user:{userId}",
                    _ => new TokenBucketRateLimiterOptions
                    {
                        TokenLimit = rateLimitingOptions.AiWrite.PermitLimit,
                        TokensPerPeriod = rateLimitingOptions.AiWrite.PermitLimit,
                        ReplenishmentPeriod = TimeSpan.FromSeconds(rateLimitingOptions.AiWrite.ReplenishmentPeriodSeconds),
                        AutoReplenishment = true,
                        QueueLimit = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    });
            });

        options.AddPolicy<string>(
            RateLimitingPolicyNames.BillingWrite,
            context =>
            {
                var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return RateLimitPartition.GetNoLimiter("anonymous");
                }

                return RateLimitPartition.GetFixedWindowLimiter(
                    $"user:{userId}",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = rateLimitingOptions.BillingWrite.PermitLimit,
                        Window = TimeSpan.FromSeconds(rateLimitingOptions.BillingWrite.WindowSeconds),
                        AutoReplenishment = true,
                        QueueLimit = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    });
            });
    }
}
