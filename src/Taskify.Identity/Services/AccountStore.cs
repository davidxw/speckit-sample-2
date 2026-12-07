using Microsoft.AspNetCore.Identity;
using Taskify.Identity.Configuration;
using Taskify.Identity.Domain;

namespace Taskify.Identity.Services;

/// <summary>
/// Reads the immutable configured account set and verifies passwords.
/// </summary>
public sealed class AccountStore
{
    private readonly Dictionary<string, UserAccount> _usersByName;
    private readonly Dictionary<Guid, UserAccount> _usersById;
    private readonly PasswordHasher<UserAccount> _passwordHasher = new();

    /// <summary>
    /// Builds the in-memory lookup from already validated startup configuration.
    /// </summary>
    /// <param name="options">Validated Identity options.</param>
    public AccountStore(Taskify.Identity.Configuration.IdentityOptions options)
    {
        _usersByName = options.Users.ToDictionary(user => user.UserName, StringComparer.OrdinalIgnoreCase);
        _usersById = options.Users.ToDictionary(user => user.Id);
    }

    /// <summary>
    /// Verifies a login without revealing whether the username or password was incorrect.
    /// </summary>
    /// <param name="userName">Candidate login name.</param>
    /// <param name="password">Candidate password.</param>
    /// <returns>The user only when both credentials are valid.</returns>
    public UserAccount? VerifyCredentials(string userName, string password)
    {
        if (!_usersByName.TryGetValue(userName, out var user))
        {
            _passwordHasher.VerifyHashedPassword(new UserAccount(
                Guid.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                _usersByName.Values.First().PasswordHash), password, password);
            return null;
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded
            ? user
            : null;
    }

    /// <summary>
    /// Finds a configured account by its stable identifier.
    /// </summary>
    /// <param name="userId">Configured user ID.</param>
    /// <returns>The account or null when it is not configured.</returns>
    public UserAccount? FindById(Guid userId) => _usersById.GetValueOrDefault(userId);

    /// <summary>
    /// Returns only public fields for all configured accounts.
    /// </summary>
    /// <returns>Public identities in configuration order.</returns>
    public IReadOnlyList<PublicUser> ListPublicUsers() =>
        _usersById.Values
            .OrderBy(user => user.Role == "ProductManager" ? 0 : 1)
            .ThenBy(user => user.DisplayName, StringComparer.Ordinal)
            .Select(user => new PublicUser(user.Id, user.DisplayName, user.Role))
            .ToArray();
}
