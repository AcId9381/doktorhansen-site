namespace DoktorHansen.Site.Navigation;

/// <summary>
/// A rendered navigation link: the visible <see cref="NavPage"/> plus whether it
/// matches the current request (for active-link highlighting).
/// </summary>
/// <param name="Title">Label shown in the menu.</param>
/// <param name="Route">Local URL the link points at.</param>
/// <param name="IsActive"><c>true</c> when this link matches the current request path.</param>
public sealed record NavMenuItem(string Title, string Route, bool IsActive);
