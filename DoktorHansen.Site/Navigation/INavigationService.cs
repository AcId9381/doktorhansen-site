using System.Security.Claims;

namespace DoktorHansen.Site.Navigation;

/// <summary>
/// Filters the <see cref="IPageRegistry"/> against a <see cref="ClaimsPrincipal"/>
/// so the menu shows only the pages the current visitor can actually reach.
/// </summary>
public interface INavigationService
{
    /// <summary>
    /// Returns the registry pages visible to <paramref name="user"/>, ordered by
    /// <see cref="NavPage.Order"/>.
    /// </summary>
    /// <param name="user">The current request principal (may be anonymous).</param>
    IReadOnlyList<NavPage> GetVisiblePages(ClaimsPrincipal user);
}
