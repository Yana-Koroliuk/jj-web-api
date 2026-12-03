using JAM.Application.Abstractions.Ai;
using JAM.Application.Abstractions.Identity;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Application.Stripe.CreateSession;
using JAM.Application.Stripe.GetPlans;
using JAM.Application.Stripe.Webhooks;
using JAM.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Respawn;
using Testcontainers.MsSql;

namespace JAM.IntegrationTests.Abstractions;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _msSqlContainer = new MsSqlBuilder().Build();
    private Respawner _respawner = default!;

    internal FakeIdentityProviderState FakeIdentityProviderState { get; } = new();

    internal FakeStripeWebhookHandlerState FakeStripeWebhookHandlerState { get; } = new();

    internal FakeRagSearchClientState FakeRagSearchClientState { get; } = new();

    protected virtual IDictionary<string, string?> GetConfigurationOverrides()
    {
        return new Dictionary<string, string?>();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            var configurationValues = new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _msSqlContainer.GetConnectionString(),
                ["Security:Jwt:Audience"] = "account",
                ["Security:Jwt:Issuer"] = "http://localhost:18080/realms/jam-auth",
                ["Security:Jwt:MetadataAddress"] = "http://localhost:18080/realms/jam-auth/.well-known/openid-configuration",
                ["Security:Jwt:RequireHttpsMetadata"] = "false",
                ["Security:Jwt:ValidateAudience"] = "true",
                ["Security:Jwt:ValidateIssuer"] = "true",
                ["Security:Jwt:ValidateLifetime"] = "true",
                ["Security:Keycloak:BaseUrl"] = "http://localhost:18080",
                ["Security:Keycloak:Realm"] = "jam-auth",
                ["Security:Keycloak:AdminClientId"] = "jam-auth-admin",
                ["Security:Keycloak:AdminClientSecret"] = "test-keycloak-client-secret",
                ["Integrations:Stripe:PublishableKey"] = "pk_test_123",
                ["Integrations:Stripe:SecretKey"] = "sk_test_123",
                ["Integrations:Stripe:WebhookSecret"] = TestConstants.TestStripeWebhookSecret,
                ["Integrations:Stripe:ReturnUrl"] = "http://localhost:5173/app/journals",
                ["Ai:OpenAi:ApiKey"] = "test-openai-api-key",
                ["Ai:OpenAi:ModelName"] = "gpt-4o-mini",
                ["Ai:OpenAi:EmbeddingModelName"] = "text-embedding-3-small",
                ["Ai:OpenAi:EmbeddingDimensions"] = "16",
                ["Ai:Rag:Enabled"] = "true",
                ["Ai:Rag:AzureSearch:Endpoint"] = "https://test.search.windows.net",
                ["Ai:Rag:AzureSearch:AdminKey"] = "test-search-admin-key",
                ["Ai:Rag:AzureSearch:IndexName"] = "test-rag-index",
                ["Ai:Rag:RetrievedUserPatternsLimit"] = "3",
                ["Quotas:FreeTier:AiAnalysesPerDay"] = "3",
                ["Quotas:FreeTier:UserPatternsPerDay"] = "3",
                ["Quotas:FreeTier:AiPersonasTotal"] = "3",
                ["Quotas:FreeTier:AiPersonasCustom"] = "1",
                ["RateLimiting:Enabled"] = "true",
                ["RateLimiting:AiWrite:PermitLimit"] = "1000",
                ["RateLimiting:AiWrite:ReplenishmentPeriodSeconds"] = "1",
                ["RateLimiting:BillingWrite:PermitLimit"] = "1000",
                ["RateLimiting:BillingWrite:WindowSeconds"] = "60",
                ["Cors:AllowedOrigins:0"] = "http://localhost:5173"
            };

            foreach (var pair in GetConfigurationOverrides())
            {
                configurationValues[pair.Key] = pair.Value;
            }

            configurationBuilder.AddInMemoryCollection(configurationValues);
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));

            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseSqlServer(_msSqlContainer.GetConnectionString());
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestConstants.TestAuthenticationScheme;
                options.DefaultChallengeScheme = TestConstants.TestAuthenticationScheme;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestConstants.TestAuthenticationScheme, options => { });

            services.RemoveAll(typeof(IChatClient));
            services.AddSingleton<IChatClient, FakeChatClient>();

            services.RemoveAll(typeof(ITextEmbeddingService));
            services.AddSingleton<ITextEmbeddingService, FakeTextEmbeddingService>();

            services.RemoveAll(typeof(IAiAnalysisRagSearchClient));
            services.AddSingleton(FakeRagSearchClientState);
            services.AddSingleton<IAiAnalysisRagSearchClient, FakeRagSearchClient>();

            services.RemoveAll(typeof(IIdentityProvider));
            services.AddSingleton(FakeIdentityProviderState);
            services.AddScoped<IIdentityProvider, FakeIdentityProvider>();

            services.RemoveAll(typeof(IQueryHandler<GetAvailablePlansQuery, List<PlanDto>>));
            services.AddScoped<IQueryHandler<GetAvailablePlansQuery, List<PlanDto>>, FakeGetAvailablePlansQueryHandler>();

            services.RemoveAll(typeof(ICommandHandler<CreateCheckoutSessionCommand, SessionDto>));
            services.AddScoped<ICommandHandler<CreateCheckoutSessionCommand, SessionDto>, FakeCreateCheckoutSessionCommandHandler>();

            services.RemoveAll(typeof(ICommandHandler<CreateCustomerPortalSessionCommand, SessionDto>));
            services.AddScoped<ICommandHandler<CreateCustomerPortalSessionCommand, SessionDto>, FakeCreateCustomerPortalSessionCommandHandler>();

            services.RemoveAll(typeof(ICommandHandler<ProcessStripeWebhookCommand>));
            services.AddSingleton(FakeStripeWebhookHandlerState);
            services.AddScoped<ICommandHandler<ProcessStripeWebhookCommand>, FakeStripeWebhookHandler>();
        });
    }

    public async Task ResetDatabaseAsync()
    {
        FakeRagSearchClientState.Reset();
        await _respawner.ResetAsync(_msSqlContainer.GetConnectionString());
    }

    public async Task InitializeAsync()
    {
        await _msSqlContainer.StartAsync();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.MigrateAsync();

        _respawner = await Respawner.CreateAsync(_msSqlContainer.GetConnectionString(),
            new RespawnerOptions { DbAdapter = DbAdapter.SqlServer });
    }

    public new async Task DisposeAsync()
    {
        await _msSqlContainer.StopAsync();
    }
}
