using Microsoft.Extensions.Options;

namespace JAM.Application.Abstractions.Configuration;

public sealed class OpenAiOptionsValidator : IValidateOptions<OpenAiOptions>
{
    public ValidateOptionsResult Validate(string? name, OpenAiOptions options)
    {
        var errors = new List<string>();

        ValidateRequired(options.ApiKey, nameof(OpenAiOptions.ApiKey), errors);
        ValidateRequired(options.ApiBaseUrl, nameof(OpenAiOptions.ApiBaseUrl), errors);
        ValidateRequired(options.ModelName, nameof(OpenAiOptions.ModelName), errors);
        ValidateRequired(options.EmbeddingModelName, nameof(OpenAiOptions.EmbeddingModelName), errors);

        if (options.EmbeddingDimensions <= 0)
        {
            errors.Add($"{nameof(OpenAiOptions.EmbeddingDimensions)} must be greater than 0.");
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
