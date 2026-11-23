using Bogus;
using JAM.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace JAM.IntegrationTests.Abstractions;

public abstract class BaseIntegrationTest : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly IServiceScope _scope;
    private readonly Func<Task> _resetDatabase;
    private readonly FakeIdentityProviderState _fakeIdentityProviderState;
    private readonly FakeStripeWebhookHandlerState _fakeStripeWebhookHandlerState;

    protected ApplicationDbContext DbContext { get; }

    protected HttpClient Client { get; }

    protected Faker Faker { get; }

    public BaseIntegrationTest(CustomWebApplicationFactory factory)
    {
        _scope = factory.Services.CreateScope();
        _resetDatabase = factory.ResetDatabaseAsync;
        _fakeIdentityProviderState = factory.FakeIdentityProviderState;
        _fakeStripeWebhookHandlerState = factory.FakeStripeWebhookHandlerState;

        DbContext = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Client = factory.CreateClient();

        Faker = new Faker();
    }

    public async Task InitializeAsync()
    {
        _fakeIdentityProviderState.Reset();
        _fakeStripeWebhookHandlerState.Reset();
        await _resetDatabase();
    }

    protected void ThrowOnGetUser(Exception exception)
    {
        _fakeIdentityProviderState.GetUserException = exception;
    }

    protected void ThrowOnUpdateUser(Exception exception)
    {
        _fakeIdentityProviderState.UpdateUserException = exception;
    }

    protected void ThrowOnStripeWebhookProcessing(Exception exception)
    {
        _fakeStripeWebhookHandlerState.ProcessingException = exception;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _scope?.Dispose();
}
