namespace JAM.Application.Abstractions.Configuration;

public sealed class OpenAiOptions
{
    public const string SectionName = "Ai:OpenAi";

    public string ApiKey { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
}
