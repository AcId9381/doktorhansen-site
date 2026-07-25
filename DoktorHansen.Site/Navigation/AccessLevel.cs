namespace DoktorHansen.Site.Navigation;

/// <summary>
/// The access tier required to reach a page. Mirrors the <c>[Authorize]</c>
/// attributes on the controllers so the navigation menu can hide links a
/// visitor cannot follow — the attributes remain the real security boundary;
/// hiding a link is UX only.
/// </summary>
public enum AccessLevel
{
    /// <summary>Reachable by anyone, signed in or not.</summary>
    Public,

    /// <summary>Reachable by any authenticated user (mirrors <c>[Authorize]</c>).</summary>
    Authenticated,

    /// <summary>Reachable only by administrators (mirrors <c>[Authorize(Policy = "Admin")]</c>).</summary>
    Admin
}
