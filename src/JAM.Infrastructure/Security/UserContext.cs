using JAM.Application.Interfaces;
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

            return Guid.TryParse(userId, out Guid parsedUserId) ? parsedUserId : throw new UnauthorizedAccessException("User id is unavailable.");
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
