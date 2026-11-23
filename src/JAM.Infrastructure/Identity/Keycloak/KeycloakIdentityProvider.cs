using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Identity;
using JAM.Infrastructure.Identity.Keycloak.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;

namespace JAM.Infrastructure.Identity.Keycloak;

public class KeycloakIdentityProvider(
    IHttpClientFactory httpClientFactory,
    IKeycloakTokenService tokenService,
    IOptions<KeycloakOptions> options,
    ILogger<KeycloakIdentityProvider> logger
) : IIdentityProvider
{
    private readonly KeycloakOptions _opt = options.Value;

    public async Task<IdentityUser> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient("keycloak-admin");
        var token = await tokenService.GetTokenAsync(cancellationToken);

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var url = $"{_opt.BaseUrl}/admin/realms/{_opt.Realm}/users/{userId}";
        using var resp = await client.GetAsync(url, cancellationToken);

        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new NotFoundException($"User profile with ID '{userId}' was not found.");
        }

        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);
            logger.LogWarning("Keycloak get user failed {Status}: {Body}", (int)resp.StatusCode, body);
            throw new UpstreamDependencyException("Identity provider is currently unavailable.");
        }

        KeycloakUserResponse? user;
        try
        {
            user = await resp.Content.ReadFromJsonAsync<KeycloakUserResponse>(cancellationToken);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Keycloak user profile response could not be parsed.");
            throw new UpstreamDependencyException("Identity provider returned an invalid user profile response.", ex);
        }
        catch (NotSupportedException ex)
        {
            logger.LogWarning(ex, "Keycloak user profile response could not be deserialized.");
            throw new UpstreamDependencyException("Identity provider returned an invalid user profile response.", ex);
        }

        if (user is null)
        {
            throw new UpstreamDependencyException("Identity provider returned an invalid user profile response.");
        }

        return new IdentityUser
        {
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
        };
    }

    public async Task UpdateUserAsync(Guid userId, IdentityUserUpdate update, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient("keycloak-admin");
        var token = await tokenService.GetTokenAsync(cancellationToken);

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var payload = new
        {
            update.Username,
            update.Email,
            update.FirstName,
            update.LastName,
        };

        var url = $"{_opt.BaseUrl}/admin/realms/{_opt.Realm}/users/{userId}";
        using var resp = await client.PutAsJsonAsync(url, payload, cancellationToken);

        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new NotFoundException($"User profile with ID '{userId}' was not found.");
        }

        if (resp.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            throw new ConflictException("Username or email already in use.");
        }

        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);
            logger.LogWarning("Keycloak update failed {Status}: {Body}", (int)resp.StatusCode, body);
            throw new UpstreamDependencyException("Identity provider is currently unavailable.");
        }
    }
}
