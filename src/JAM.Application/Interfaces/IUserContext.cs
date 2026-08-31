namespace JAM.Application.Interfaces;

public interface IUserContext
{
    Guid UserId { get; }

    string Email { get; }

    bool IsAuthenticated { get; }
}
