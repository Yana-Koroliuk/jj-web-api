using JAM.Application.AiAnalyses.Create;
using JAM.Application.Stripe.CreateSession;
using JAM.Domain.AiAnalyses;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.IntegrationTests.Abstractions;
using JAM.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace JAM.IntegrationTests.RateLimiting;

public class RateLimitingTests : IClassFixture<RateLimitingWebApplicationFactory>, IAsyncLifetime
{
    private readonly RateLimitingWebApplicationFactory _factory;
    private readonly IServiceScope _scope;

    private ApplicationDbContext DbContext { get; }

    public RateLimitingTests(RateLimitingWebApplicationFactory factory)
    {
        _factory = factory;
        _scope = factory.Services.CreateScope();
        DbContext = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    }

    [Fact]
    public async Task AnonymousPublicRequests_Should_NotBeRateLimited()
    {
        var client = CreateAnonymousClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/billing/plans")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/billing/plans")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/billing/plans")).StatusCode);
    }

    [Fact]
    public async Task AnonymousProtectedRequests_Should_ReturnUnauthorized_WithoutRateLimiting()
    {
        var client = CreateAnonymousClient();
        var command = new CreateCheckoutSessionCommand("price_test_pro");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/billing/checkout-session", command)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/billing/checkout-session", command)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/billing/checkout-session", command)).StatusCode);
    }

    [Fact]
    public async Task AiWrite_Should_ThrottleBeforeNormalGet_AndNotPersistRejectedRequest()
    {
        var userId = Guid.NewGuid();
        var client = CreateAuthenticatedClient(userId);
        var comparisonClient = CreateAuthenticatedClient(Guid.NewGuid());

        var journal = new Journal
        {
            Name = "Rate Limited Journal",
            UserId = userId
        };

        await DbContext.Journals.AddAsync(journal);
        await DbContext.SaveChangesAsync();

        var journalItem = new JournalItem
        {
            UserId = userId,
            JournalId = journal.Id,
            ContentPlain = "A focused journal entry for analysis.",
            ContentJson = "{}"
        };

        var aiPersona = new AiPersona
        {
            UserId = userId,
            Name = "Test Persona",
            Description = "Analytical mentor",
            Characteristics = "Calm",
            AvatarSource = "icon:Bot"
        };

        await DbContext.JournalItems.AddAsync(journalItem);
        await DbContext.AiPersonas.AddAsync(aiPersona);
        await DbContext.SaveChangesAsync();

        Assert.Equal(HttpStatusCode.OK, (await comparisonClient.GetAsync("/api/users/quotas")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await comparisonClient.GetAsync("/api/users/quotas")).StatusCode);

        var command = new CreateAiAnalysisCommand(journalItem.Id, aiPersona.Id);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/ai-analyses", command)).StatusCode);

        var throttledResponse = await client.PostAsJsonAsync("/api/ai-analyses", command);

        await AssertRateLimitedAsync(throttledResponse, "ai-write");
        Assert.Equal(1, await DbContext.AiAnalyses.AsNoTracking().CountAsync(x => x.UserId == userId));
        Assert.Equal(1, await DbContext.AiAnalysisQuotaUsages.AsNoTracking().CountAsync(x => x.UserId == userId));
    }

    [Fact]
    public async Task BillingWrite_Should_UseNamedPolicy()
    {
        var client = CreateAuthenticatedClient(Guid.NewGuid());
        var command = new CreateCheckoutSessionCommand("price_test_pro");

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/billing/checkout-session", command)).StatusCode);

        var throttledResponse = await client.PostAsJsonAsync("/api/billing/checkout-session", command);

        await AssertRateLimitedAsync(throttledResponse, "billing-write");
    }

    [Fact]
    public async Task StripeWebhook_Should_NotBeRateLimited_When_RequestIsAnonymous()
    {
        var client = _factory.CreateClient();
        var payload = """
            {
              "id":"evt_test_rate_limit",
              "object":"event",
              "type":"checkout.session.completed",
              "data":{"object":{"id":"cs_test_123","object":"checkout.session","customer":"cus_test_123"}}
            }
            """;

        var firstRequest = CreateWebhookRequest(payload, "valid_signature");
        var secondRequest = CreateWebhookRequest(payload, "valid_signature");
        var thirdRequest = CreateWebhookRequest(payload, "valid_signature");

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(firstRequest)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(secondRequest)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(thirdRequest)).StatusCode);
    }

    [Fact]
    public async Task HealthEndpoints_Should_BypassRateLimiting()
    {
        var client = CreateAnonymousClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/alive")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/alive")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/alive")).StatusCode);
        Assert.True((await client.GetAsync("/ready")).StatusCode is HttpStatusCode.OK or HttpStatusCode.ServiceUnavailable);

        var healthResponse = await client.GetAsync("/health");

        Assert.True(healthResponse.StatusCode is HttpStatusCode.OK or HttpStatusCode.ServiceUnavailable);
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();

    public Task DisposeAsync()
    {
        _scope.Dispose();
        return Task.CompletedTask;
    }

    private HttpClient CreateAuthenticatedClient(Guid userId)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestConstants.TestUserIdHeader, userId.ToString());
        return client;
    }

    private HttpClient CreateAnonymousClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestConstants.TestAnonymousHeader, "true");
        return client;
    }

    private static async Task AssertRateLimitedAsync(HttpResponseMessage response, string expectedPolicy)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.TryGetValues("Retry-After", out var retryAfterValues));
        Assert.NotEmpty(retryAfterValues);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status429TooManyRequests, problem.Status);
        Assert.Equal("Too Many Requests", problem.Title);
        Assert.Equal("Rate limit exceeded. Please retry later.", problem.Detail);
        Assert.Equal("RATE_LIMIT_EXCEEDED", problem.Extensions["error"]?.ToString());
        Assert.Equal(expectedPolicy, problem.Extensions["policy"]?.ToString());
        Assert.True(problem.Extensions.ContainsKey("retryAfterSeconds"));
    }

    private static HttpRequestMessage CreateWebhookRequest(string payload, string signature)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/stripe")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };

        request.Headers.Add(TestConstants.TestAnonymousHeader, "true");
        request.Headers.Add("Stripe-Signature", signature);

        return request;
    }
}

public sealed class RateLimitingWebApplicationFactory : CustomWebApplicationFactory
{
    protected override IDictionary<string, string?> GetConfigurationOverrides()
    {
        return new Dictionary<string, string?>
        {
            ["RateLimiting:AiWrite:PermitLimit"] = "1",
            ["RateLimiting:AiWrite:ReplenishmentPeriodSeconds"] = "60",
            ["RateLimiting:BillingWrite:PermitLimit"] = "1",
            ["RateLimiting:BillingWrite:WindowSeconds"] = "60"
        };
    }
}
