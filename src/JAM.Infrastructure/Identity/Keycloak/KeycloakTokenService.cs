using JAM.Application.Abstractions.Configuration;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace JAM.Infrastructure.Identity.Keycloak;

public interface IKeycloakTokenService
{
    Task<string> GetTokenAsync(CancellationToken cancellationToken);
}

public sealed class KeycloakTokenService(
    IHttpClientFactory httpClientFactory,
    IOptions<KeycloakOptions> options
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
        resp.EnsureSuccessStatusCode();

        using var stream = await resp.Content.ReadAsStreamAsync(cancellationToken);
        var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return json.RootElement.GetProperty("access_token").GetString()!;
    }
}
