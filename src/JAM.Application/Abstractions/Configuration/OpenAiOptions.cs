namespace JAM.Application.Abstractions.Configuration;

public sealed class OpenAiOptions
{
    public const string SectionName = "Ai:OpenAi";

    public string ApiKey { get; set; } = string.Empty;
    public string ApiBaseUrl { get; set; } = "https://api.openai.com/v1";
    public string ModelName { get; set; } = string.Empty;
    public string EmbeddingModelName { get; set; } = "text-embedding-3-small";
    public int EmbeddingDimensions { get; set; } = 1536;
}
