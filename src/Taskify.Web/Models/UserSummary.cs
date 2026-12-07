namespace Taskify.Web.Models;

/// <summary>
/// Represents the user information safe for the authenticated frontend.
/// </summary>
/// <param name="Id">Stable user ID.</param>
/// <param name="DisplayName">User-facing display name.</param>
/// <param name="Role">Configured role name.</param>
public sealed record UserSummary(Guid Id, string DisplayName, string Role);
