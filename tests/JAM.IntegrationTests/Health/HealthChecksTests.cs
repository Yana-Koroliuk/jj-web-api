using JAM.IntegrationTests.Abstractions;
using System.Net;

namespace JAM.IntegrationTests.Health;

public class HealthChecksTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task AliveEndpoint_Should_ReturnOk()
    {
        var response = await Client.GetAsync("/alive");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/ready")]
    [InlineData("/health")]
    public async Task DbHealthEndpoints_Should_ReturnAHealthReport(string endpoint)
    {
        var response = await Client.GetAsync(endpoint);
        var payload = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode is HttpStatusCode.OK or HttpStatusCode.ServiceUnavailable);
        Assert.False(string.IsNullOrWhiteSpace(payload));
    }
}
