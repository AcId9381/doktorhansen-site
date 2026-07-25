using System.Security.Claims;

using DoktorHansen.Site.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoktorHansen.Site.Controllers;

/// <summary>
/// The authenticated <c>My Profile</c> page: shows the signed-in user their
/// display name and current application role(s). Requires an authenticated
/// session via <see cref="AuthorizeAttribute"/>; an anonymous request is
/// redirected to the configured login path. Registered as
/// <see cref="Navigation.AccessLevel.Authenticated"/> in the navigation registry.
/// </summary>
[Authorize]
public sealed class ProfileController : Controller
{
    /// <summary>Renders the current user's profile (name and roles).</summary>
    /// <remarks>
    /// Reads the display name and role claims from the current
    /// <see cref="ClaimsPrincipal"/>; an authenticated user with no application
    /// roles gets an empty role list (handled by the view).
    /// </remarks>
    /// <returns>The Profile view populated from the current principal.</returns>
    public IActionResult Index()
    {
        var name = User.Identity?.Name ?? "(unknown)";

        var roles = User.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .OrderBy(role => role, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return View(new ProfileViewModel(name, roles));
    }
}
