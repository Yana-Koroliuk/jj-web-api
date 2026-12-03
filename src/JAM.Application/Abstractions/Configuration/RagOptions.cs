namespace JAM.Application.Abstractions.Configuration;

public sealed class RagOptions
{
    public const string SectionName = "Ai:Rag";

    public bool Enabled { get; set; }
    public int MaxJournalItemsToIndexPerAnalysis { get; set; } = 200;
    public int CurrentJournalSharePercent { get; set; } = 80;
    public int RetrievedJournalItemsLimit { get; set; } = 10;
    public int RetrievedUserPatternsLimit { get; set; } = 3;
    public int RetrievedGuidanceLimit { get; set; } = 3;
    public AzureSearchRagOptions AzureSearch { get; set; } = new();
}

public sealed class AzureSearchRagOptions
{
    public string Endpoint { get; set; } = string.Empty;
    public string AdminKey { get; set; } = string.Empty;
    public string IndexName { get; set; } = "jam-rag-documents";
    public string ApiVersion { get; set; } = "2024-07-01";
    public bool SemanticSearchEnabled { get; set; }
    public string SemanticConfigurationName { get; set; } = "default-semantic-config";
}
