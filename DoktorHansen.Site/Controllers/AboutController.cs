using Microsoft.AspNetCore.Mvc;

namespace DoktorHansen.Site.Controllers;

/// <summary>
/// The public <c>About</c> page — a professional bio / landing page reachable by
/// anyone, signed in or not. Registered as <see cref="Navigation.AccessLevel.Public"/>
/// in the navigation registry (see <c>docs/navigation.md</c>).
/// </summary>
public sealed class AboutController : Controller
{
    /// <summary>Renders the public About / bio page.</summary>
    /// <returns>The About view.</returns>
    public IActionResult Index() => View();
}
