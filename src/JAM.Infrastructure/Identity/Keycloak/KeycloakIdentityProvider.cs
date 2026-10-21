using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;

namespace JAM.Infrastructure.Identity.Keycloak;

public class KeycloakIdentityProvider(
    IHttpClientFactory httpClientFactory,
    IKeycloakTokenService tokenService,
    IOptions<KeycloakOptions> options,
    ILogger<KeycloakIdentityProvider> logger
) : IIdentityProvider
{
    private readonly KeycloakOptions _opt = options.Value;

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

        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);
            logger.LogWarning("Keycloak update failed {Status}: {Body}", (int)resp.StatusCode, body);

            if ((int)resp.StatusCode == 409)
                throw new InvalidOperationException("Username or email already in use.");

            resp.EnsureSuccessStatusCode();
        }
    }
}
