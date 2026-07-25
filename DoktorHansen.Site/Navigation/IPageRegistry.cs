namespace DoktorHansen.Site.Navigation;

/// <summary>
/// The single source of truth for the site's navigable pages. Each page is
/// declared once (title, route, access level, order); the navigation menu and
/// any future sitemap read from here rather than hard-coding links.
/// </summary>
public interface IPageRegistry
{
    /// <summary>All declared pages, in no particular order.</summary>
    IReadOnlyList<NavPage> Pages { get; }
}
