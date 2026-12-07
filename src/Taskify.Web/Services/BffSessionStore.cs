using System.Collections.Concurrent;
using System.Security.Cryptography;
using Taskify.Web.Models;

namespace Taskify.Web.Services;

/// <summary>
/// Keeps upstream bearer tokens server-side and binds them to protected browser sessions.
/// </summary>
public sealed class BffSessionStore
{
    private readonly ConcurrentDictionary<string, BffSession> _sessions = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Creates a process-local BFF session store.
    /// </summary>
    /// <param name="timeProvider">UTC time source for session expiry.</param>
    public BffSessionStore(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Stores the upstream token and returns a random opaque key for the auth cookie.
    /// </summary>
    /// <param name="token">Identity bearer token.</param>
    /// <param name="user">Authenticated user public information.</param>
    /// <param name="expiresAt">Identity session expiration.</param>
    /// <returns>Opaque BFF session key.</returns>
    public string Create(string token, UserSummary user, DateTimeOffset expiresAt)
    {
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _sessions[id] = new BffSession(token, user, expiresAt);
        return id;
    }

    /// <summary>
    /// Finds a live BFF session without exposing its bearer token to browser code.
    /// </summary>
    /// <param name="id">Opaque session key stored in the protected cookie ticket.</param>
    /// <returns>The session or null when it is missing or expired.</returns>
    public BffSession? Find(string id)
    {
        if (!_sessions.TryGetValue(id, out var session) || session.ExpiresAt <= _timeProvider.GetUtcNow())
        {
            return null;
        }

        return session;
    }

    /// <summary>
    /// Removes a BFF session after upstream revocation.
    /// </summary>
    /// <param name="id">Opaque BFF session key.</param>
    public void Remove(string id) => _sessions.TryRemove(id, out _);
}

/// <summary>
/// Holds private server-side session data for downstream requests.
/// </summary>
/// <param name="Token">Opaque upstream Identity token.</param>
/// <param name="User">Public identity used in the UI.</param>
/// <param name="ExpiresAt">UTC upstream session expiration.</param>
public sealed record BffSession(string Token, UserSummary User, DateTimeOffset ExpiresAt);
