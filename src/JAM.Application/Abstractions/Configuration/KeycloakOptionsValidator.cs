using Microsoft.Extensions.Options;

namespace JAM.Application.Abstractions.Configuration;

public sealed class KeycloakOptionsValidator : IValidateOptions<KeycloakOptions>
{
    public ValidateOptionsResult Validate(string? name, KeycloakOptions options)
    {
        var errors = new List<string>();

        ValidateRequired(options.BaseUrl, nameof(KeycloakOptions.BaseUrl), errors);
        ValidateRequired(options.Realm, nameof(KeycloakOptions.Realm), errors);
        ValidateRequired(options.AdminClientId, nameof(KeycloakOptions.AdminClientId), errors);
        ValidateRequired(options.AdminClientSecret, nameof(KeycloakOptions.AdminClientSecret), errors);

        if (!string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri))
            {
                errors.Add($"{nameof(KeycloakOptions.BaseUrl)} must be a valid absolute URL.");
            }
            else if (baseUri.Scheme != Uri.UriSchemeHttp &&
                baseUri.Scheme != Uri.UriSchemeHttps)
            {
                errors.Add($"{nameof(KeycloakOptions.BaseUrl)} must be an HTTP/HTTPS URL.");
            }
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
