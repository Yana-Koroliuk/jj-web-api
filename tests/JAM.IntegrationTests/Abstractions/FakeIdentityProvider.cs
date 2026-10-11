using JAM.Application.Abstractions.Identity;

namespace JAM.IntegrationTests.Abstractions;

internal sealed class FakeIdentityProvider : IIdentityProvider
{
    public Task UpdateUserAsync(Guid userId, IdentityUserUpdate update, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
