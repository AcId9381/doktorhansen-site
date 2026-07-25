using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace DoktorHansen.Site.Authentication;

/// <summary>
/// Assigns application roles to a signed-in principal from the configured
/// <see cref="RoleAllowlistOptions"/> allowlist. Google authenticates the user
/// but issues no app roles, so a user's subject/email is matched against the
/// allowlist and the corresponding <see cref="ClaimTypes.Role"/> claims are
/// added.
/// </summary>
/// <remarks>
/// <para>
/// Roles are computed on every authentication rather than baked into the cookie,
/// so an allowlist change takes effect on the next request without forcing a
/// re-login.
/// </para>
/// <para>
/// <see cref="IClaimsTransformation"/> may run more than once per request, so the
/// transformation is idempotent: a role already present is never added twice.
/// It also only ever adds roles — it never removes claims established by the
/// authentication handler (e.g. the test handler or the dev stub).
/// </para>
/// </remarks>
public sealed class RoleAllowlistClaimsTransformation(IOptionsMonitor<RoleAllowlistOptions> options)
    : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not { IsAuthenticated: true })
        {
            return Task.FromResult(principal);
        }

        var identity = (ClaimsIdentity)principal.Identity;

        // The principal is identified by either its subject or its email; match
        // the allowlist against both so config can key on whichever is handy.
        var identifiers = GetIdentifiers(principal);
        if (identifiers.Count == 0)
        {
            return Task.FromResult(principal);
        }

        foreach (var (role, allowed) in options.CurrentValue.Roles)
        {
            var isAllowed = allowed.Any(entry => identifiers.Contains(entry));
            if (isAllowed && !principal.IsInRole(role))
            {
                identity.AddClaim(new Claim(identity.RoleClaimType, role));
            }
        }

        return Task.FromResult(principal);
    }

    /// <summary>
    /// Collects the principal's subject and (verified) email from the several
    /// claim types they can arrive under (short JWT names or the mapped SOAP
    /// URIs), so matching does not depend on the handler's inbound-claim mapping.
    /// </summary>
    /// <remarks>
    /// The subject (<c>sub</c>) is immutable and always trusted. The email is
    /// only included when the provider asserts <c>email_verified == true</c>: an
    /// unverified or attacker-controlled email must never inherit a role. Keying
    /// an allowlist entry on the subject is therefore the most robust choice.
    /// </remarks>
    private static HashSet<string> GetIdentifiers(ClaimsPrincipal principal)
    {
        var identifiers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddClaimValues(principal, identifiers, ClaimTypes.NameIdentifier, "sub");

        if (HasVerifiedEmail(principal))
        {
            AddClaimValues(principal, identifiers, ClaimTypes.Email, "email");
        }

        return identifiers;
    }

    private static void AddClaimValues(
        ClaimsPrincipal principal, HashSet<string> identifiers, params string[] claimTypes)
    {
        foreach (var claimType in claimTypes)
        {
            foreach (var claim in principal.FindAll(claimType))
            {
                if (!string.IsNullOrWhiteSpace(claim.Value))
                {
                    identifiers.Add(claim.Value);
                }
            }
        }
    }

    /// <summary>
    /// True when the principal carries an <c>email_verified</c> claim set to
    /// <c>true</c>. Absent or <c>false</c> means the email is not trusted for
    /// role matching.
    /// </summary>
    private static bool HasVerifiedEmail(ClaimsPrincipal principal) =>
        bool.TryParse(principal.FindFirst("email_verified")?.Value, out var verified) && verified;
}
