namespace JAM.Application.Abstractions.Security;

public interface IUserContext
{
    Guid UserId { get; }

    string Email { get; }

    bool IsAuthenticated { get; }
}
