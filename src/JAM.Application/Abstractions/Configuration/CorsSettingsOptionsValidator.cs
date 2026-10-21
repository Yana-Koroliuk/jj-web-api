using Microsoft.Extensions.Options;

namespace JAM.Application.Abstractions.Configuration;

public sealed class CorsSettingsOptionsValidator : IValidateOptions<CorsSettingsOptions>
{
    public ValidateOptionsResult Validate(string? name, CorsSettingsOptions options)
    {
        var errors = new List<string>();

        if (options.AllowedOrigins.Length == 0)
        {
            errors.Add($"{nameof(CorsSettingsOptions.AllowedOrigins)} must contain at least one origin.");
        }

        foreach (var origin in options.AllowedOrigins)
        {
            if (string.IsNullOrWhiteSpace(origin))
            {
                errors.Add($"{nameof(CorsSettingsOptions.AllowedOrigins)} cannot contain empty values.");
                continue;
            }

            if (!ConfigurationValidation.IsAbsoluteHttpUri(origin))
            {
                errors.Add($"{nameof(CorsSettingsOptions.AllowedOrigins)} value '{origin}' must be a valid absolute HTTP/HTTPS URL.");
            }
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
