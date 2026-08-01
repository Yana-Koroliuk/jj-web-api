namespace JAM.Application.Interfaces;

public interface IUserContext
{
    bool IsAuthenticated { get; }

    Guid UserId { get; }
}
