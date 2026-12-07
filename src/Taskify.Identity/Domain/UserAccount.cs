namespace Taskify.Identity.Domain;

/// <summary>
/// Stores a configured user's public identity and secret password verifier.
/// </summary>
/// <param name="Id">Stable configured user identifier.</param>
/// <param name="UserName">Unique login name.</param>
/// <param name="DisplayName">Distinct name shown to other team members.</param>
/// <param name="Role">Either ProductManager or Engineer.</param>
/// <param name="PasswordHash">Secret-provisioned password hash, never returned by an API.</param>
public sealed record UserAccount(
    Guid Id,
    string UserName,
    string DisplayName,
    string Role,
    string PasswordHash);

/// <summary>
/// Represents the limited identity fields that may cross the service boundary.
/// </summary>
/// <param name="Id">Stable user identifier.</param>
/// <param name="DisplayName">User-facing display name.</param>
/// <param name="Role">Configured role name.</param>
public sealed record PublicUser(Guid Id, string DisplayName, string Role);
