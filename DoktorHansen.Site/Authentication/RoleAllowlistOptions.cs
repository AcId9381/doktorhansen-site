namespace DoktorHansen.Site.Authentication;

/// <summary>
/// App-side role allowlist, bound from the <c>Oidc</c> configuration section.
/// Google authenticates a user but issues no application roles, so roles are
/// assigned here: each role maps to the set of Google subjects or email
/// addresses granted that role.
/// </summary>
/// <remarks>
/// Shape in configuration (see <c>appsettings.json</c>):
/// <code>
/// "Oidc": {
///   "Roles": {
///     "Admin": [ "someone@example.com" ],
///     "User":  [ "1078…subject…", "another@example.com" ]
///   }
/// }
/// </code>
/// Matching is case-insensitive and compares against both the subject
/// (<c>sub</c>) and email claims of the signed-in principal.
/// </remarks>
public sealed class RoleAllowlistOptions
{
    /// <summary>The configuration section these options bind to.</summary>
    public const string SectionName = "Oidc";

    /// <summary>
    /// Role name → allowed principals (each a Google subject or email address).
    /// </summary>
    public Dictionary<string, string[]> Roles { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
