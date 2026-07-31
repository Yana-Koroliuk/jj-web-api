using Bogus;
using JAM.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace JAM.IntegrationTests.Abstractions;

public abstract class BaseIntegrationTest : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly IServiceScope _scope;
    private readonly Func<Task> _resetDatabase;

    protected ApplicationDbContext DbContext { get; }

    protected HttpClient Client { get; }

    protected Faker Faker { get; }

    public BaseIntegrationTest(CustomWebApplicationFactory factory)
    {
        _scope = factory.Services.CreateScope();
        _resetDatabase = factory.ResetDatabaseAsync;

        DbContext = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Client = factory.CreateClient();

        Faker = new Faker();
    }

    public Task InitializeAsync() => _resetDatabase();

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _scope?.Dispose();
}
