using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DoktorHansen.Site.Test.Infrastructure;

/// <summary>
/// Fake auth handler for integration tests.
/// Control auth per request via headers:
///   - X-Test-Auth: "off" → anonymous (no user)
///   - X-Test-User: "{name}" (default: "TestUser")
///   - X-Test-Roles: "RoleA,RoleB" (comma-separated; optional)
/// </summary>
public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "TestScheme";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.TryGetValue("X-Test-Auth", out var authHeader) &&
            string.Equals(authHeader.ToString(), "off", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var name = Request.Headers.TryGetValue("X-Test-User", out var userHeader)
            ? (string.IsNullOrWhiteSpace(userHeader.ToString()) ? "TestUser" : userHeader.ToString())
            : "TestUser";

        var rolesCsv = Request.Headers.TryGetValue("X-Test-Roles", out var rolesHeader)
            ? rolesHeader.ToString()
            : string.Empty;

        var claims = new List<Claim> { new(ClaimTypes.Name, name) };

        if (!string.IsNullOrWhiteSpace(rolesCsv))
        {
            claims.AddRange(rolesCsv.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(role => new Claim(ClaimTypes.Role, role.Trim())));
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
