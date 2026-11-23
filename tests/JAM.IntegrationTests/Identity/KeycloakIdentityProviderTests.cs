using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Exceptions;
using JAM.Infrastructure.Identity.Keycloak;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text.Json;

namespace JAM.IntegrationTests.Identity;

public class KeycloakIdentityProviderTests
{
    [Fact]
    public async Task GetUserAsync_ShouldThrowUpstreamDependencyException_When_UserProfileResponseIsMalformedJson()
    {
        var identityProvider = new KeycloakIdentityProvider(
            new SingleClientHttpClientFactory(new HttpClient(new StubHttpMessageHandler(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("not-json")
                }))),
            new StubKeycloakTokenService("access-token"),
            Options.Create(new KeycloakOptions
            {
                BaseUrl = "http://keycloak.local",
                Realm = "jam-auth"
            }),
            NullLogger<KeycloakIdentityProvider>.Instance);

        var ex = await Assert.ThrowsAsync<UpstreamDependencyException>(
            () => identityProvider.GetUserAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.Equal("Identity provider returned an invalid user profile response.", ex.Message);
        Assert.IsType<JsonException>(ex.InnerException);
    }

    private sealed class StubKeycloakTokenService(string token) : IKeycloakTokenService
    {
        public Task<string> GetTokenAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(token);
        }
    }

    private sealed class SingleClientHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
        {
            return client;
        }
    }

    private sealed class StubHttpMessageHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(response);
        }
    }
}
