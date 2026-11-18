using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace JAM.IntegrationTests.Abstractions;

public class TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.TryGetValue(TestConstants.TestAnonymousHeader, out var anonymousHeader) &&
            bool.TryParse(anonymousHeader.ToString(), out var anonymous) &&
            anonymous)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var userId = Request.Headers.TryGetValue(TestConstants.TestUserIdHeader, out var userIdHeader) &&
            !string.IsNullOrWhiteSpace(userIdHeader.ToString())
                ? userIdHeader.ToString()
                : TestConstants.TestUserId;

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, TestConstants.TestUserName),
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Email, userId == TestConstants.TestUserId
                ? TestConstants.TestUserEmail
                : $"user.{userId[..Math.Min(8, userId.Length)]}@jam.local")
        };

        if (Request.Headers.TryGetValue(TestConstants.TestAdminHeader, out var adminHeader) &&
            bool.TryParse(adminHeader.ToString(), out var isAdmin) &&
            isAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, TestConstants.TestAdminRole));
        }

        var identity = new ClaimsIdentity(claims, TestConstants.TestAuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, TestConstants.TestAuthenticationScheme);

        var result = AuthenticateResult.Success(ticket);

        return Task.FromResult(result);
    }
}
