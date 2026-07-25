namespace DoktorHansen.Site.Navigation;

/// <summary>
/// A single page declared in the navigation registry: its display title, the
/// local route it links to, the <see cref="AccessLevel"/> required to reach it,
/// and its position in the menu.
/// </summary>
/// <param name="Title">Human-readable label shown in the menu.</param>
/// <param name="Route">Local (app-relative) URL the link points at, e.g. <c>/about</c>.</param>
/// <param name="Access">Access tier required to reach the page.</param>
/// <param name="Order">Display order; lower values appear first.</param>
public sealed record NavPage(string Title, string Route, AccessLevel Access, int Order);
