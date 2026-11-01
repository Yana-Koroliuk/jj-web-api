using Microsoft.Extensions.Options;

namespace JAM.Application.Abstractions.Configuration;

public sealed class FreeTierQuotaOptionsValidator : IValidateOptions<FreeTierQuotaOptions>
{
    public ValidateOptionsResult Validate(string? name, FreeTierQuotaOptions options)
    {
        var errors = new List<string>();

        if (options.AiAnalysesPerDay < 1)
        {
            errors.Add($"{nameof(FreeTierQuotaOptions.AiAnalysesPerDay)} must be greater than or equal to 1.");
        }

        if (options.UserPatternsPerDay < 1)
        {
            errors.Add($"{nameof(FreeTierQuotaOptions.UserPatternsPerDay)} must be greater than or equal to 1.");
        }

        if (options.AiPersonasTotal < 1)
        {
            errors.Add($"{nameof(FreeTierQuotaOptions.AiPersonasTotal)} must be greater than or equal to 1.");
        }

        if (options.AiPersonasCustom < 1)
        {
            errors.Add($"{nameof(FreeTierQuotaOptions.AiPersonasCustom)} must be greater than or equal to 1.");
        }

        if (options.AiPersonasCustom > options.AiPersonasTotal)
        {
            errors.Add($"{nameof(FreeTierQuotaOptions.AiPersonasCustom)} must be less than or equal to {nameof(FreeTierQuotaOptions.AiPersonasTotal)}.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
