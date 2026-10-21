namespace JAM.Application.Abstractions.Configuration;

public sealed class CorsSettingsOptions
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = [];
}
