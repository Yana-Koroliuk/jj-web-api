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
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, TestConstants.TestUserName),
            new Claim(ClaimTypes.NameIdentifier, TestConstants.TestUserId),
            new Claim(ClaimTypes.Email, TestConstants.TestUserEmail)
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
