using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.RateLimiting;
using Taskify.Identity.Domain;
using Taskify.Identity.Services;

namespace Taskify.Identity.Endpoints;

/// <summary>
/// Maps login, sign-out, and internal session-introspection API routes.
/// </summary>
public static class SessionEndpoints
{
    private const string GenericLoginError = "Authentication required or credentials invalid.";

    /// <summary>
    /// Adds the versioned session endpoints, including credential-protected introspection.
    /// </summary>
    /// <param name="app">Application endpoint route builder.</param>
    /// <returns>The same builder for endpoint registration chaining.</returns>
    public static IEndpointRouteBuilder MapSessionEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/sessions", CreateSession)
            .RequireRateLimiting("login");
        app.MapDelete("/api/v1/sessions/current", RevokeCurrentSession);
        app.MapPost("/api/v1/internal/session-introspection", IntrospectSession);
        return app;
    }

    /// <summary>
    /// Verifies credentials and returns a one-time opaque session token.
    /// </summary>
    private static IResult CreateSession(
        LoginRequest? request,
        AccountStore accounts,
        SessionStore sessions,
        HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (request is null
            || string.IsNullOrWhiteSpace(request.UserName)
            || request.UserName.Length > 100
            || string.IsNullOrWhiteSpace(request.Password)
            || request.Password.Length > 1024)
        {
            return ApiError.Validation("Username and password must be provided within their limits.");
        }

        var user = accounts.VerifyCredentials(request.UserName, request.Password);
        if (user is null)
        {
            return Results.Json(
                new { error = new { code = "unauthorized", message = GenericLoginError } },
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var session = sessions.Create(user.Id);
        return Results.Json(
            new
            {
                token = session.Token,
                expiresAt = session.ExpiresAt,
                user = new PublicUser(user.Id, user.DisplayName, user.Role)
            },
            statusCode: StatusCodes.Status201Created);
    }

    /// <summary>
    /// Revokes the authenticated current session.
    /// </summary>
    private static IResult RevokeCurrentSession(HttpContext context, SessionStore sessions)
    {
        if (!TryReadUserToken(context, sessions, out var token))
        {
            return ApiError.Unauthorized();
        }

        context.Response.Headers.CacheControl = "no-store";
        sessions.Revoke(token);
        return Results.NoContent();
    }

    /// <summary>
    /// Validates a user token only for a caller with the separate service credential.
    /// </summary>
    private static IResult IntrospectSession(
        IntrospectionRequest? request,
        HttpContext context,
        Taskify.Identity.Configuration.IdentityOptions options,
        SessionStore sessions,
        AccountStore accounts)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!HasServiceCredential(context, options.ServiceCredential))
        {
            return ApiError.Unauthorized();
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Token) || request.Token.Length > 512)
        {
            return ApiError.Validation("A bounded session token is required.");
        }

        var session = sessions.FindActive(request.Token);
        var user = session is null ? null : accounts.FindById(session.UserId);
        if (user is null)
        {
            return Results.Json(new { active = false });
        }

        return Results.Json(new
        {
            active = true,
            user = new PublicUser(user.Id, user.DisplayName, user.Role),
            expiresAt = session!.ExpiresAt
        });
    }

    /// <summary>
    /// Extracts an active user token from the standard bearer authorization header.
    /// </summary>
    private static bool TryReadUserToken(HttpContext context, SessionStore sessions, out string token)
    {
        token = string.Empty;
        var header = context.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        token = header["Bearer ".Length..].Trim();
        return token.Length is > 0 and <= 512 && sessions.FindActive(token) is not null;
    }

    /// <summary>
    /// Compares the service credential without returning or logging either value.
    /// </summary>
    private static bool HasServiceCredential(HttpContext context, string expected)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var supplied = Encoding.UTF8.GetBytes(header["Bearer ".Length..].Trim());
        var configured = Encoding.UTF8.GetBytes(expected);
        return supplied.Length == configured.Length
            && CryptographicOperations.FixedTimeEquals(supplied, configured);
    }

    private sealed record LoginRequest(string? UserName, string? Password);

    private sealed record IntrospectionRequest(string? Token);
}

/// <summary>
/// Maps the authenticated configured-user listing.
/// </summary>
public static class UserEndpoints
{
    /// <summary>
    /// Adds the protected user-list endpoint used for task assignment.
    /// </summary>
    /// <param name="app">Application endpoint route builder.</param>
    /// <returns>The same builder for endpoint registration chaining.</returns>
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/users", ListUsers);
        return app;
    }

    /// <summary>
    /// Lists public user identities after validating the caller session.
    /// </summary>
    private static IResult ListUsers(HttpContext context, AccountStore accounts, SessionStore sessions)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return ApiError.Unauthorized();
        }

        var token = header["Bearer ".Length..].Trim();
        if (token.Length is 0 or > 512 || sessions.FindActive(token) is null)
        {
            return ApiError.Unauthorized();
        }

        context.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new { items = accounts.ListPublicUsers() });
    }
}

/// <summary>
/// Creates consistent validation and authentication error envelopes for Identity routes.
/// </summary>
internal static class ApiError
{
    /// <summary>
    /// Returns the common validation error shape.
    /// </summary>
    /// <param name="message">Safe client-facing validation detail.</param>
    /// <returns>A 400 JSON response.</returns>
    public static IResult Validation(string message) =>
        Results.Json(
            new { error = new { code = "validation_error", message } },
            statusCode: StatusCodes.Status400BadRequest);

    /// <summary>
    /// Returns the generic authentication error shape.
    /// </summary>
    /// <returns>A 401 JSON response.</returns>
    public static IResult Unauthorized() =>
        Results.Json(
            new { error = new { code = "unauthorized", message = "Authentication required or credentials invalid." } },
            statusCode: StatusCodes.Status401Unauthorized);
}
