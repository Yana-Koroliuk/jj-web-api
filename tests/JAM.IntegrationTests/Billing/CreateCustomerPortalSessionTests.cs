using JAM.Application.DTOs;
using JAM.Application.Stripe.CreateSession;
using JAM.IntegrationTests.Abstractions;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Billing;

public class CreateCustomerPortalSessionTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task CreateCustomerPortalSession_Should_ReturnSession()
    {
        var command = new CreateCustomerPortalSessionCommand();

        var response = await Client.PostAsJsonAsync("/api/billing/customer-portal-session", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var session = await response.Content.ReadFromJsonAsync<SessionDto>();
        Assert.NotNull(session);
        Assert.False(string.IsNullOrWhiteSpace(session.Id));
        Assert.False(string.IsNullOrWhiteSpace(session.Url));
    }
}
