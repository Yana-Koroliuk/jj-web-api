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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            configurationBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Stripe:WebhookSecret"] = TestConstants.TestStripeWebhookSecret
            });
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

            services.RemoveAll(typeof(IIdentityProvider));
            services.AddScoped<IIdentityProvider, FakeIdentityProvider>();

            services.RemoveAll(typeof(IQueryHandler<GetAvailablePlansQuery, List<PlanDto>>));
            services.AddScoped<IQueryHandler<GetAvailablePlansQuery, List<PlanDto>>, FakeGetAvailablePlansQueryHandler>();

            services.RemoveAll(typeof(ICommandHandler<CreateCheckoutSessionCommand, SessionDto>));
            services.AddScoped<ICommandHandler<CreateCheckoutSessionCommand, SessionDto>, FakeCreateCheckoutSessionCommandHandler>();

            services.RemoveAll(typeof(ICommandHandler<CreateCustomerPortalSessionCommand, SessionDto>));
            services.AddScoped<ICommandHandler<CreateCustomerPortalSessionCommand, SessionDto>, FakeCreateCustomerPortalSessionCommandHandler>();

            services.RemoveAll(typeof(ICommandHandler<ProcessStripeWebhookCommand>));
            services.AddScoped<ICommandHandler<ProcessStripeWebhookCommand>, FakeStripeWebhookHandler>();
        });
    }

    public async Task ResetDatabaseAsync()
    {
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
