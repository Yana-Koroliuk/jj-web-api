using JAM.Application.Abstractions.Identity;

namespace JAM.IntegrationTests.Abstractions;

internal sealed class FakeIdentityProviderState
{
    public Exception? GetUserException { get; set; }

    public Exception? UpdateUserException { get; set; }

    public void Reset()
    {
        GetUserException = null;
        UpdateUserException = null;
    }
}

internal sealed class FakeIdentityProvider(FakeIdentityProviderState state) : IIdentityProvider
{
    public Task<IdentityUser> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (state.GetUserException is not null)
        {
            throw state.GetUserException;
        }

        return Task.FromResult(new IdentityUser
        {
            FirstName = "Test",
            LastName = "User",
            Username = "test.user",
            Email = "test.user@jam.local"
        });
    }

    public Task UpdateUserAsync(Guid userId, IdentityUserUpdate update, CancellationToken cancellationToken)
    {
        if (state.UpdateUserException is not null)
        {
            throw state.UpdateUserException;
        }

        return Task.CompletedTask;
    }
}
