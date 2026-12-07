namespace Taskify.Identity.Domain;

/// <summary>
/// Stores a user's volatile session using only a verifier of the bearer token.
/// </summary>
/// <param name="TokenVerifier">SHA-256 verifier indexed by the session store.</param>
/// <param name="UserId">Configured user owning the session.</param>
/// <param name="CreatedAt">UTC session creation time.</param>
/// <param name="ExpiresAt">UTC expiration time.</param>
/// <param name="IsRevoked">Whether the session has been revoked.</param>
public sealed record UserSession(
    string TokenVerifier,
    Guid UserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    bool IsRevoked);

/// <summary>
/// Contains a newly issued token once, for the response that creates the session.
/// </summary>
/// <param name="Token">Opaque bearer token; never persisted or logged.</param>
/// <param name="ExpiresAt">UTC token expiration time.</param>
public sealed record CreatedSession(string Token, DateTimeOffset ExpiresAt);
