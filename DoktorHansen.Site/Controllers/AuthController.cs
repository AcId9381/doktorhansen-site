using System.Security.Claims;
using DoktorHansen.Site.Authentication;
using DoktorHansen.WebInfra;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoktorHansen.Site.Controllers;

/// <summary>
/// Sign-in and sign-out endpoints. Interactive login uses OpenID Connect
/// (Google) outside Development; Development keeps a <see cref="DevelopmentOnlyAttribute"/>
/// stub. Both sign the user into the <see cref="AuthSchemes.Cookie"/> session.
/// </summary>
[Route("auth")]
public sealed class AuthController(IWebHostEnvironment environment) : Controller
{
    /// <summary>
    /// Roles the dev stub can sign in as, keyed case-insensitively to their
    /// canonical name. Signing in as <c>Admin</c> exercises the admin tier;
    /// <c>User</c> an authenticated non-admin; anonymous is simply staying (or
    /// logging) out. These are the tiers the "Role-aware nav" / "Tiered pages"
    /// work needs to verify by hand in Development.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> DevRoles =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Admin"] = "Admin",
            ["User"] = "User"
        };

    /// <summary>The default dev-login role, kept for back-compat with <c>/auth/login</c>.</summary>
    private const string DefaultDevRole = "Admin";

    /// <summary>
    /// Development-only stub login: signs a principal for the chosen
    /// <paramref name="role"/> straight into the cookie, bypassing any external
    /// provider. Returns <c>404</c> outside Development (via
    /// <see cref="DevelopmentOnlyAttribute"/>), where the real OpenID Connect
    /// flow at <c>/auth/challenge</c> is used instead.
    /// </summary>
    /// <remarks>
    /// <paramref name="role"/> is optional and defaults to <c>Admin</c> so the
    /// bare <c>/auth/login</c> keeps its historical behaviour. It is matched
    /// case-insensitively against <see cref="DevRoles"/>; an unknown value is a
    /// <c>400</c> rather than a silent Admin sign-in. This lets a developer
    /// exercise the anonymous / non-admin / Admin tiers locally, e.g.
    /// <c>/auth/login?role=User</c> for a non-admin session.
    /// </remarks>
    [AllowAnonymous]
    [DevelopmentOnly]
    [HttpGet("login")]
    public async Task<IActionResult> DevLogin(
        [FromQuery] string? role = null, [FromQuery] string? returnUrl = null)
    {
        if (!TryResolveRole(role, out var resolvedRole))
        {
            // Don't echo the raw (rejected) role back; list only the known-good
            // role names, which are a fixed set — never user input.
            return BadRequest($"Unknown role. Valid roles: {string.Join(", ", DevRoles.Values)}.");
        }

        var slug = resolvedRole.ToLowerInvariant();
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, $"dev-{slug}"),
            new Claim(ClaimTypes.Name, $"dev-{slug}"),
            new Claim(ClaimTypes.Role, resolvedRole)
        };
        var identity = new ClaimsIdentity(claims, AuthSchemes.Cookie);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(AuthSchemes.Cookie, principal, new AuthenticationProperties
        {
            IsPersistent = true
        });

        return LocalRedirectOrHome(returnUrl);
    }

    /// <summary>
    /// Resolves an optional requested <paramref name="role"/> to its canonical
    /// name. A null/blank value defaults to <see cref="DefaultDevRole"/>; a known
    /// role (case-insensitive) resolves to its canonical form; anything else
    /// fails. Returns <c>false</c> for an unknown role so the caller can reject it.
    /// </summary>
    private static bool TryResolveRole(string? role, out string resolvedRole)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            resolvedRole = DefaultDevRole;
            return true;
        }

        if (DevRoles.TryGetValue(role.Trim(), out var match))
        {
            resolvedRole = match;
            return true;
        }

        resolvedRole = string.Empty;
        return false;
    }

    /// <summary>
    /// Starts the interactive OpenID Connect login by issuing a challenge on the
    /// <see cref="AuthSchemes.Oidc"/> scheme; the handler redirects to Google and,
    /// on return, signs the user into the cookie. This is the cookie's configured
    /// <c>LoginPath</c> outside Development. In Development (where OIDC is not
    /// wired) it falls back to the stub login.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("challenge")]
    public IActionResult StartOidcLogin([FromQuery] string? returnUrl = null)
    {
        var target = SafeReturnUrl(returnUrl);

        if (environment.IsDevelopment())
        {
            return LocalRedirect($"/auth/login?returnUrl={Uri.EscapeDataString(target)}");
        }

        var properties = new AuthenticationProperties { RedirectUri = target };
        return Challenge(properties, AuthSchemes.Oidc);
    }

    /// <summary>
    /// Signs the user out by clearing the cookie session. Google publishes no
    /// end-session endpoint, so RP-initiated logout is not possible; clearing the
    /// local cookie is the effective sign-out. Available in every environment.
    /// </summary>
    /// <remarks>
    /// Anonymous is allowed so an unauthenticated POST is an idempotent no-op
    /// (clearing nothing) rather than bouncing to the login challenge.
    /// Antiforgery protection is retained.
    /// </remarks>
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromForm] string? returnUrl = "/")
    {
        await HttpContext.SignOutAsync(AuthSchemes.Cookie);
        return LocalRedirectOrHome(returnUrl);
    }

    /// <summary>Redirects to a safe local <paramref name="returnUrl"/>, or home.</summary>
    private IActionResult LocalRedirectOrHome(string? returnUrl) => LocalRedirect(SafeReturnUrl(returnUrl));

    /// <summary>
    /// Returns <paramref name="returnUrl"/> when it is a local URL, else <c>"/"</c>,
    /// guarding against open-redirect via an attacker-supplied return target.
    /// </summary>
    private string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/";
}
