namespace DoktorHansen.Site.Authentication;

/// <summary>
/// Application role names, kept in one place so the authorization policy, the
/// navigation registry, and any role checks never drift on a magic string
/// (the same rationale as <see cref="AuthSchemes"/>).
/// </summary>
public static class AppRoles
{
    /// <summary>
    /// The administrator role. Granted from the OIDC allowlist by
    /// <c>RoleAllowlistClaimsTransformation</c> and required by the
    /// <c>Admin</c> authorization policy.
    /// </summary>
    public const string Admin = "Admin";
}
