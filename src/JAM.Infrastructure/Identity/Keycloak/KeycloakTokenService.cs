using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace JAM.Infrastructure.Identity.Keycloak;

public interface IKeycloakTokenService
{
    Task<string> GetTokenAsync(CancellationToken cancellationToken);
}

public sealed class KeycloakTokenService(
    IHttpClientFactory httpClientFactory,
    IOptions<KeycloakOptions> options,
    ILogger<KeycloakTokenService> logger
) : IKeycloakTokenService
{
    private readonly KeycloakOptions _opt = options.Value;

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient("keycloak-auth");
        var url = $"{_opt.BaseUrl}/realms/{_opt.Realm}/protocol/openid-connect/token";

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _opt.AdminClientId,
            ["client_secret"] = _opt.AdminClientSecret
        });

        using var resp = await client.PostAsync(url, form, cancellationToken);

        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);
            logger.LogWarning("Keycloak token request failed {Status}: {Body}", (int)resp.StatusCode, body);
            throw new UpstreamDependencyException("Identity provider is currently unavailable.");
        }

        try
        {
            using var stream = await resp.Content.ReadAsStreamAsync(cancellationToken);
            var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var accessToken = json.RootElement.GetProperty("access_token").GetString();

            return !string.IsNullOrWhiteSpace(accessToken)
                ? accessToken
                : throw new UpstreamDependencyException("Identity provider returned an invalid token response.");
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Keycloak token response could not be parsed.");
            throw new UpstreamDependencyException("Identity provider returned an invalid token response.", ex);
        }
        catch (KeyNotFoundException ex)
        {
            logger.LogWarning(ex, "Keycloak token response did not contain an access token.");
            throw new UpstreamDependencyException("Identity provider returned an invalid token response.", ex);
        }
    }
}
