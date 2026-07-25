using DoktorHansen.Site.Authentication;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoktorHansen.Site.Controllers;

/// <summary>
/// The administrator dashboard (currently a stub). Reachable only by users in the
/// <see cref="AppRoles.Admin"/> role via the <c>Admin</c> authorization policy:
/// authenticated non-admins receive a <c>403</c> (the <c>Forbidden</c> error view),
/// and anonymous users are redirected to login. Registered as
/// <see cref="Navigation.AccessLevel.Admin"/> in the navigation registry.
/// </summary>
[Authorize(Policy = AppRoles.Admin)]
public sealed class AdminController : Controller
{
    /// <summary>Renders the admin dashboard stub.</summary>
    /// <returns>The Admin view.</returns>
    public IActionResult Index() => View();
}
