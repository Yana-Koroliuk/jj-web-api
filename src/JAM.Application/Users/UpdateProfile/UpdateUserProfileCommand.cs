using JAM.Application.Abstractions.Identity;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;

namespace JAM.Application.Users.UpdateProfile;

public record UpdateUserProfileCommand(string? FirstName, string? LastName, string? Username, string? Email) : ICommand;

public class UpdateUserProfileCommandHandler(IUserContext userContext, IIdentityProvider identityProvider) : ICommandHandler<UpdateUserProfileCommand>
{
    public async Task Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var update = new IdentityUserUpdate
        {
            Username = request.Username,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
        };

        await identityProvider.UpdateUserAsync(userContext.UserId, update, cancellationToken);
    }
}
