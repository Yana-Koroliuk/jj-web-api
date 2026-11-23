namespace JAM.Application.Abstractions.Identity;

public class IdentityUser
{
    public string? Username { get; init; }
    public string? Email { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
}

public class IdentityUserUpdate
{
    public string? Username { get; init; }
    public string? Email { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
}

public interface IIdentityProvider
{
    Task<IdentityUser> GetUserAsync(Guid userId, CancellationToken cancellationToken);
    Task UpdateUserAsync(Guid userId, IdentityUserUpdate update, CancellationToken cancellationToken);
}
