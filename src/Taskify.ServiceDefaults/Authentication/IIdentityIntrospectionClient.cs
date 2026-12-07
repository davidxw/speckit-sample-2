namespace Taskify.ServiceDefaults.Authentication;

/// <summary>
/// Validates an opaque user session through the Identity service boundary.
/// </summary>
public interface IIdentityIntrospectionClient
{
    /// <summary>
    /// Returns the authenticated user for an active session, or null for an invalid session.
    /// </summary>
    /// <param name="token">The user bearer token supplied to the protected API.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The user identity when the session is active; otherwise null.</returns>
    /// <exception cref="IdentityServiceUnavailableException">Identity could not validate the session.</exception>
    Task<AuthenticatedUser?> ValidateSessionAsync(string token, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents the validated identity returned by Identity introspection.
/// </summary>
/// <param name="Id">Stable configured user identifier.</param>
/// <param name="DisplayName">User-facing display name.</param>
/// <param name="Role">Configured role name.</param>
public sealed record AuthenticatedUser(Guid Id, string DisplayName, string Role);

/// <summary>
/// Signals that the Identity dependency could not safely validate a session.
/// </summary>
public sealed class IdentityServiceUnavailableException : Exception
{
    /// <summary>
    /// Initializes the dependency failure without including credential or token values.
    /// </summary>
    /// <param name="message">Safe failure detail.</param>
    /// <param name="innerException">Optional transport or protocol failure.</param>
    public IdentityServiceUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
