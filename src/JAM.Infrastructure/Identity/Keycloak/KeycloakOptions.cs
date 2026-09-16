namespace JAM.Infrastructure.Identity.Keycloak;

public class KeycloakOptions
{
    public required string BaseUrl { get; init; }
    public required string Realm { get; init; }
    public required string AdminClientId { get; init; }
    public required string AdminClientSecret { get; init; }
}
