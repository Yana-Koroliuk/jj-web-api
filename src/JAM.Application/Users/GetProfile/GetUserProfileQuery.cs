using JAM.Application.Abstractions.Identity;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;

namespace JAM.Application.Users.GetProfile;

public record GetUserProfileQuery() : IQuery<UserProfileDto>;

public sealed class GetUserProfileQueryHandler(IUserContext userContext, IIdentityProvider identityProvider)
    : IQueryHandler<GetUserProfileQuery, UserProfileDto>
{
    public async Task<UserProfileDto> Handle(GetUserProfileQuery request, CancellationToken cancellationToken)
    {
        var user = await identityProvider.GetUserAsync(userContext.UserId, cancellationToken);

        return new UserProfileDto(
            FirstName: user.FirstName,
            LastName: user.LastName,
            Username: user.Username,
            Email: user.Email);
    }
}
