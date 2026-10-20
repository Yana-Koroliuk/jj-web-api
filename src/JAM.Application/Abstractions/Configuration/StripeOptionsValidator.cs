using Microsoft.Extensions.Options;

namespace JAM.Application.Abstractions.Configuration;

public sealed class StripeOptionsValidator : IValidateOptions<StripeOptions>
{
    public ValidateOptionsResult Validate(string? name, StripeOptions options)
    {
        var errors = new List<string>();

        ValidateRequired(options.PublishableKey, nameof(StripeOptions.PublishableKey), errors);
        ValidateRequired(options.SecretKey, nameof(StripeOptions.SecretKey), errors);
        ValidateRequired(options.WebhookSecret, nameof(StripeOptions.WebhookSecret), errors);
        ValidateRequired(options.ReturnUrl, nameof(StripeOptions.ReturnUrl), errors);

        if (!string.IsNullOrWhiteSpace(options.ReturnUrl))
        {
            if (!Uri.TryCreate(options.ReturnUrl, UriKind.Absolute, out var returnUri))
            {
                errors.Add($"{nameof(StripeOptions.ReturnUrl)} must be a valid absolute URL.");
            }
            else if (returnUri.Scheme != Uri.UriSchemeHttp &&
                returnUri.Scheme != Uri.UriSchemeHttps)
            {
                errors.Add($"{nameof(StripeOptions.ReturnUrl)} must be an HTTP/HTTPS URL.");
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
