using Microsoft.Extensions.Options;

namespace JAM.Application.Abstractions.Configuration;

public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        var errors = new List<string>();

        ValidateRequired(options.Audience, nameof(JwtOptions.Audience), errors);
        ValidateRequired(options.Issuer, nameof(JwtOptions.Issuer), errors);
        ValidateRequired(options.MetadataAddress, nameof(JwtOptions.MetadataAddress), errors);

        if (!string.IsNullOrWhiteSpace(options.Issuer) &&
            !ConfigurationValidation.IsAbsoluteHttpUri(options.Issuer))
        {
            errors.Add($"{nameof(JwtOptions.Issuer)} must be a valid absolute HTTP/HTTPS URL.");
        }

        if (!string.IsNullOrWhiteSpace(options.MetadataAddress) &&
            !ConfigurationValidation.IsAbsoluteHttpUri(options.MetadataAddress))
        {
            errors.Add($"{nameof(JwtOptions.MetadataAddress)} must be a valid absolute HTTP/HTTPS URL.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    private static void ValidateRequired(string value, string fieldName, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{fieldName} is required.");
        }
    }
}
