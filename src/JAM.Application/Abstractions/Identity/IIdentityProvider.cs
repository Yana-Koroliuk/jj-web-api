namespace JAM.Application.Abstractions.Identity;

public class IdentityUserUpdate
{
    public string? Username { get; init; }
    public string? Email { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
}

public interface IIdentityProvider
{
    Task UpdateUserAsync(Guid userId, IdentityUserUpdate update, CancellationToken cancellationToken);
}
