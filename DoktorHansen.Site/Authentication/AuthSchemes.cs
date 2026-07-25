namespace DoktorHansen.Site.Authentication;

/// <summary>
/// Authentication scheme names used across the site, in one place so the
/// controller, DI wiring, and tests never drift on a magic string.
/// </summary>
public static class AuthSchemes
{
    /// <summary>
    /// The cookie scheme. This is the sign-in/session scheme: it holds the
    /// authenticated principal regardless of how the user signed in (the dev
    /// stub in Development, or OpenID Connect elsewhere).
    /// </summary>
    public const string Cookie = "AppCookie";

    /// <summary>
    /// The OpenID Connect scheme. Registered only outside Development and used
    /// as the interactive challenge that populates the <see cref="Cookie"/>.
    /// </summary>
    public const string Oidc = "oidc";
}
