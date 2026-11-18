using Microsoft.Extensions.Options;

namespace JAM.Application.Abstractions.Configuration;

public sealed class RateLimitingOptionsValidator : IValidateOptions<RateLimitingOptions>
{
    public ValidateOptionsResult Validate(string? name, RateLimitingOptions options)
    {
        if (!options.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        var errors = new List<string>();

        ValidateTokenBucketOptions(options.AiWrite, nameof(RateLimitingOptions.AiWrite), errors);
        ValidateFixedWindowOptions(options.BillingWrite, nameof(RateLimitingOptions.BillingWrite), errors);

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    private static void ValidateTokenBucketOptions(TokenBucketRateLimitOptions options, string sectionName, List<string> errors)
    {
        ValidatePositive(options.PermitLimit, $"{sectionName}:{nameof(TokenBucketRateLimitOptions.PermitLimit)}", errors);
        ValidatePositive(options.ReplenishmentPeriodSeconds, $"{sectionName}:{nameof(TokenBucketRateLimitOptions.ReplenishmentPeriodSeconds)}", errors);
    }

    private static void ValidateFixedWindowOptions(FixedWindowRateLimitOptions options, string sectionName, List<string> errors)
    {
        ValidatePositive(options.PermitLimit, $"{sectionName}:{nameof(FixedWindowRateLimitOptions.PermitLimit)}", errors);
        ValidatePositive(options.WindowSeconds, $"{sectionName}:{nameof(FixedWindowRateLimitOptions.WindowSeconds)}", errors);
    }

    private static void ValidatePositive(int value, string fieldName, List<string> errors)
    {
        if (value <= 0)
        {
            errors.Add($"{fieldName} must be greater than zero.");
        }
    }
}
