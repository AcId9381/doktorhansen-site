namespace DoktorHansen.Site.Models;

/// <summary>
/// View model for the authenticated <c>My Profile</c> page: the signed-in user's
/// display name and the application roles currently granted to them.
/// </summary>
/// <param name="Name">The signed-in user's display name (<c>User.Identity.Name</c>).</param>
/// <param name="Roles">
/// The roles the current principal holds (e.g. <c>Admin</c>), ordered alphabetically.
/// Empty when the user is authenticated but has no application roles.
/// </param>
public sealed record ProfileViewModel(string Name, IReadOnlyList<string> Roles);
