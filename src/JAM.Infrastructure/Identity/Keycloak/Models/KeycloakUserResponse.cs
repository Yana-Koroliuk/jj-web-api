namespace JAM.Infrastructure.Identity.Keycloak.Models;

internal sealed record KeycloakUserResponse(
    string? Username,
    string? Email,
    string? FirstName,
    string? LastName);
