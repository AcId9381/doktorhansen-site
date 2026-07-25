using System.Security.Claims;

using DoktorHansen.Site.Authentication;

namespace DoktorHansen.Site.Navigation;

/// <summary>
/// Default <see cref="INavigationService"/>: keeps only the pages whose
/// <see cref="AccessLevel"/> the current principal satisfies. The rules mirror
/// the controllers' authorization; they are a UX filter, not a security check.
/// </summary>
public sealed class NavigationService(IPageRegistry registry) : INavigationService
{
    /// <inheritdoc />
    public IReadOnlyList<NavPage> GetVisiblePages(ClaimsPrincipal user) =>
        registry.Pages
            .Where(page => IsVisibleTo(page, user))
            .OrderBy(page => page.Order)
            .ToList();

    private static bool IsVisibleTo(NavPage page, ClaimsPrincipal user) => page.Access switch
    {
        AccessLevel.Public => true,
        AccessLevel.Authenticated => user.Identity?.IsAuthenticated == true,
        AccessLevel.Admin => user.IsInRole(AppRoles.Admin),
        _ => false
    };
}
