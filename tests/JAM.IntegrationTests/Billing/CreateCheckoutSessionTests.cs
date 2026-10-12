using JAM.Application.DTOs;
using JAM.Application.Stripe.CreateSession;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Billing;

public class CreateCheckoutSessionTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task CreateCheckoutSession_Should_ReturnSession_When_CommandIsValid()
    {
        var command = new CreateCheckoutSessionCommand("price_test_pro");

        var response = await Client.PostAsJsonAsync("/api/billing/checkout-session", command);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var session = await response.Content.ReadFromJsonAsync<SessionDto>();
        Assert.NotNull(session);
        Assert.False(string.IsNullOrWhiteSpace(session.Id));
        Assert.False(string.IsNullOrWhiteSpace(session.Url));
    }

    [Fact]
    public async Task CreateCheckoutSession_Should_ReturnBadRequest_When_PriceIdIsEmpty()
    {
        var command = new CreateCheckoutSessionCommand(string.Empty);

        var response = await Client.PostAsJsonAsync("/api/billing/checkout-session", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation Error", problem.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
    }
}
