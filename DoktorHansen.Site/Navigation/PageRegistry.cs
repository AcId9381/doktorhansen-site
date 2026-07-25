namespace DoktorHansen.Site.Navigation;

/// <summary>
/// The static page registry: Home plus the three access-tiered pages (see the
/// "Tiered pages" card). This is the single source of truth for the navigation
/// menu; the access levels mirror the controllers' <c>[Authorize]</c> attributes.
/// </summary>
public sealed class PageRegistry : IPageRegistry
{
    /// <inheritdoc />
    public IReadOnlyList<NavPage> Pages { get; } =
    [
        new NavPage("Home", "/", AccessLevel.Public, 0),
        new NavPage("About", "/about", AccessLevel.Public, 10),
        new NavPage("My Profile", "/profile", AccessLevel.Authenticated, 20),
        new NavPage("Admin", "/admin", AccessLevel.Admin, 30)
    ];
}
