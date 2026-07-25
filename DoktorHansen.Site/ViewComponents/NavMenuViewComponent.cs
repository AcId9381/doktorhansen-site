using DoktorHansen.Site.Navigation;

using Microsoft.AspNetCore.Mvc;

namespace DoktorHansen.Site.ViewComponents;

/// <summary>
/// Renders the header navigation menu: the pages the current visitor can reach
/// (via <see cref="INavigationService"/>), with the current page highlighted.
/// </summary>
public sealed class NavMenuViewComponent(INavigationService navigation) : ViewComponent
{
    /// <summary>Builds the visible, order-preserving menu for the current request.</summary>
    public IViewComponentResult Invoke()
    {
        var currentPath = HttpContext.Request.Path.Value ?? "/";

        var items = navigation.GetVisiblePages(HttpContext.User)
            .Select(page => new NavMenuItem(page.Title, page.Route, IsActive(currentPath, page.Route)))
            .ToList();

        return View(items);
    }

    /// <summary>
    /// A page is active when the request path equals its route, or (for non-root
    /// routes) is nested under it, e.g. <c>/profile/settings</c> highlights
    /// <c>/profile</c>. The root (<c>/</c>) matches only itself so it isn't
    /// highlighted on every page.
    /// </summary>
    private static bool IsActive(string currentPath, string route)
    {
        if (route == "/")
        {
            return currentPath == "/";
        }

        return currentPath.Equals(route, StringComparison.OrdinalIgnoreCase)
            || currentPath.StartsWith(route + "/", StringComparison.OrdinalIgnoreCase);
    }
}
