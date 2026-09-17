using FluentAssertions;
using JAM.Application.DTOs;
using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Users;

public class GetSubscriptionFeaturesForUserTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetFeatures_Should_ReturnFeatures_When_UserIsAuthenticated()
    {
        var response = await Client.GetAsync("/api/users/features");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var subscriptionFeatures = await response.Content.ReadFromJsonAsync<SubscriptionFeaturesDto>();
        subscriptionFeatures.Should().NotBeNull();
    }
}
