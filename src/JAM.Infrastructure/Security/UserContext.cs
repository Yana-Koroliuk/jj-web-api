using JAM.Application.Abstractions.Security;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace JAM.Infrastructure.Security;

internal sealed class UserContext(IHttpContextAccessor httpContextAccessor) : IUserContext
{
    public Guid UserId
    {
        get
        {
            var userId = httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new UnauthorizedAccessException("User context is unavailable.");

            return Guid.TryParse(userId, out var parsedUserId)
                ? parsedUserId
                : throw new UnauthorizedAccessException("User id is unavailable.");
        }
    }

    public string Email
    {
        get
        {
            var email = httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Email)
                ?? throw new UnauthorizedAccessException("User context is unavailable.");

            return email;
        }
    }

    public bool IsAuthenticated
    {
        get
        {
            return httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated
                ?? throw new UnauthorizedAccessException("User context is unavailable.");
        }
    }
}
