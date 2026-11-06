using JAM.Application.DTOs;
using JAM.Domain.Abstractions.Constants;
using JAM.IntegrationTests.Abstractions;
using System.Net;
using System.Text.Json;

namespace JAM.IntegrationTests.Users;

public class GetSubscriptionFeaturesForUserTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public async Task GetFeatures_Should_ReturnNullCustomerId_When_UserHasNoStripeMapping()
    {
        var response = await Client.GetAsync("/api/users/features");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(content);
        var root = json.RootElement;

        Assert.True(root.TryGetProperty("customerId", out var customerId));
        Assert.Equal(JsonValueKind.Null, customerId.ValueKind);
        Assert.False(root.TryGetProperty("cutomerId", out _));

        var subscriptionFeatures = JsonSerializer.Deserialize<SubscriptionFeaturesDto>(content, JsonOptions);
        Assert.NotNull(subscriptionFeatures);
        Assert.Null(subscriptionFeatures.CustomerId);
        Assert.Empty(subscriptionFeatures.ActiveFeatures);
    }

    [Fact]
    public async Task GetFeatures_Should_ReturnCustomerIdAndFeatures_When_UserHasStripeMapping()
    {
        await TestDataSeeder.GrantProFeatureAsync(DbContext);

        var response = await Client.GetAsync("/api/users/features");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(content);
        var root = json.RootElement;

        Assert.True(root.TryGetProperty("customerId", out var customerId));
        Assert.Equal("cus_test", customerId.GetString());
        Assert.False(root.TryGetProperty("cutomerId", out _));

        var subscriptionFeatures = JsonSerializer.Deserialize<SubscriptionFeaturesDto>(content, JsonOptions);
        Assert.NotNull(subscriptionFeatures);
        Assert.Equal("cus_test", subscriptionFeatures.CustomerId);
        Assert.Contains(FeatureFlags.ProFeature, subscriptionFeatures.ActiveFeatures);
    }
}
