using Microsoft.Extensions.Options;

namespace JAM.Application.Abstractions.Configuration;

public sealed class RagOptionsValidator : IValidateOptions<RagOptions>
{
    public ValidateOptionsResult Validate(string? name, RagOptions options)
    {
        var errors = new List<string>();

        if (options.MaxJournalItemsToIndexPerAnalysis <= 0)
        {
            errors.Add($"{nameof(RagOptions.MaxJournalItemsToIndexPerAnalysis)} must be greater than 0.");
        }

        if (options.CurrentJournalSharePercent is <= 0 or >= 100)
        {
            errors.Add($"{nameof(RagOptions.CurrentJournalSharePercent)} must be between 1 and 99.");
        }

        if (options.RetrievedJournalItemsLimit <= 0)
        {
            errors.Add($"{nameof(RagOptions.RetrievedJournalItemsLimit)} must be greater than 0.");
        }

        if (options.RetrievedUserPatternsLimit < 0)
        {
            errors.Add($"{nameof(RagOptions.RetrievedUserPatternsLimit)} cannot be negative.");
        }

        if (options.RetrievedGuidanceLimit < 0)
        {
            errors.Add($"{nameof(RagOptions.RetrievedGuidanceLimit)} cannot be negative.");
        }

        if (options.Enabled)
        {
            ValidateRequired(options.AzureSearch.Endpoint, $"{nameof(RagOptions.AzureSearch)}.{nameof(AzureSearchRagOptions.Endpoint)}", errors);
            ValidateRequired(options.AzureSearch.AdminKey, $"{nameof(RagOptions.AzureSearch)}.{nameof(AzureSearchRagOptions.AdminKey)}", errors);
            ValidateRequired(options.AzureSearch.IndexName, $"{nameof(RagOptions.AzureSearch)}.{nameof(AzureSearchRagOptions.IndexName)}", errors);
            ValidateRequired(options.AzureSearch.ApiVersion, $"{nameof(RagOptions.AzureSearch)}.{nameof(AzureSearchRagOptions.ApiVersion)}", errors);
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    private static void ValidateRequired(string value, string fieldName, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{fieldName} is required when RAG is enabled.");
        }
    }
}
