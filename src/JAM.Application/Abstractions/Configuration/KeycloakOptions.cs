namespace JAM.Application.Abstractions.Configuration;

public sealed class KeycloakOptions
{
    public const string SectionName = "Security:Keycloak";

    public string BaseUrl { get; set; } = string.Empty;
    public string Realm { get; set; } = string.Empty;
    public string AdminClientId { get; set; } = string.Empty;
    public string AdminClientSecret { get; set; } = string.Empty;
}
