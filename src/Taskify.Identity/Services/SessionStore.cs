using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Taskify.Identity.Configuration;
using Taskify.Identity.Domain;

namespace Taskify.Identity.Services;

/// <summary>
/// Issues, validates, and revokes volatile opaque sessions.
/// </summary>
public sealed class SessionStore
{
    private readonly ConcurrentDictionary<string, UserSession> _sessions = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _sessionLifetime;

    /// <summary>
    /// Creates a session store using the configured lifetime and UTC clock.
    /// </summary>
    /// <param name="options">Validated Identity options.</param>
    /// <param name="timeProvider">Clock for deterministic expiration checks.</param>
    public SessionStore(IdentityOptions options, TimeProvider timeProvider)
    {
        _sessionLifetime = options.SessionLifetime;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Creates a random bearer token and stores only its verifier.
    /// </summary>
    /// <param name="userId">Authenticated configured user.</param>
    /// <returns>The one-time response token and its expiry.</returns>
    public CreatedSession Create(Guid userId)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        var now = _timeProvider.GetUtcNow();
        var verifier = CreateVerifier(token);
        _sessions[verifier] = new UserSession(verifier, userId, now, now.Add(_sessionLifetime), false);
        return new CreatedSession(token, now.Add(_sessionLifetime));
    }

    /// <summary>
    /// Resolves an active token to its configured user ID and expiration.
    /// </summary>
    /// <param name="token">Opaque bearer token.</param>
    /// <returns>The active session, or null when absent, expired, or revoked.</returns>
    public UserSession? FindActive(string token)
    {
        var verifier = CreateVerifier(token);
        if (!_sessions.TryGetValue(verifier, out var session)
            || session.IsRevoked
            || session.ExpiresAt <= _timeProvider.GetUtcNow())
        {
            return null;
        }

        return session;
    }

    /// <summary>
    /// Revokes an active token and prevents future validation.
    /// </summary>
    /// <param name="token">Opaque bearer token.</param>
    /// <returns>True when the session was active and has been revoked.</returns>
    public bool Revoke(string token)
    {
        var verifier = CreateVerifier(token);
        while (_sessions.TryGetValue(verifier, out var session))
        {
            if (session.IsRevoked || session.ExpiresAt <= _timeProvider.GetUtcNow())
            {
                return false;
            }

            if (_sessions.TryUpdate(verifier, session with { IsRevoked = true }, session))
            {
                return true;
            }
        }

        return false;
    }

    private static string CreateVerifier(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
