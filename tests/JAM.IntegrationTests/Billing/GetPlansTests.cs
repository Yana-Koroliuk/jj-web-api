using JAM.Application.DTOs;
using JAM.IntegrationTests.Abstractions;
using System.Net;
using System.Net.Http.Json;

namespace JAM.IntegrationTests.Billing;

public class GetPlansTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task GetPlans_Should_ReturnAvailablePlans()
    {
        var response = await Client.GetAsync("/api/billing/plans");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var plans = await response.Content.ReadFromJsonAsync<List<PlanDto>>();
        Assert.NotNull(plans);
        Assert.NotEmpty(plans);
        Assert.All(plans, x => Assert.False(string.IsNullOrWhiteSpace(x.PriceId)));
    }
}
