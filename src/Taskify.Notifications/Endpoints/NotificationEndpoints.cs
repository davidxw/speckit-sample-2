using Taskify.ServiceDefaults.Authentication;

namespace Taskify.Notifications.Endpoints;

/// <summary>
/// Maps the authenticated, intentionally empty notification read contract.
/// </summary>
public static class NotificationEndpoints
{
    /// <summary>
    /// Adds the versioned notifications endpoint.
    /// </summary>
    /// <param name="app">Application endpoint route builder.</param>
    /// <returns>The same builder for endpoint registration chaining.</returns>
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/notifications", ListNotifications);
        return app;
    }

    /// <summary>
    /// Returns an empty collection only after Identity validates the user session.
    /// </summary>
    private static async Task<IResult> ListNotifications(
        HttpContext context,
        IIdentityIntrospectionClient identity,
        CancellationToken cancellationToken)
    {
        var authorization = await NotificationAuthorization.RequireUserAsync(
            context,
            identity,
            cancellationToken);
        if (authorization is not null)
        {
            return authorization;
        }

        return Results.Ok(new { items = Array.Empty<object>() });
    }
}

/// <summary>
/// Provides fail-closed authorization and safe errors for notification reads.
/// </summary>
internal static class NotificationAuthorization
{
    /// <summary>
    /// Requires an active user session before exposing the notification collection.
    /// </summary>
    /// <param name="context">Incoming HTTP request.</param>
    /// <param name="identity">Identity introspection client.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>Null for an authorized user or a terminal response.</returns>
    public static async Task<IResult?> RequireUserAsync(
        HttpContext context,
        IIdentityIntrospectionClient identity,
        CancellationToken cancellationToken)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Unauthorized();
        }

        var token = header["Bearer ".Length..].Trim();
        if (token.Length is 0 or > 512)
        {
            return Unauthorized();
        }

        try
        {
            return await identity.ValidateSessionAsync(token, cancellationToken) is null
                ? Unauthorized()
                : null;
        }
        catch (IdentityServiceUnavailableException)
        {
            return Results.Json(
                new { error = new { code = "service_unavailable", message = "A required service is unavailable." } },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    /// <summary>
    /// Returns a generic authentication error.
    /// </summary>
    private static IResult Unauthorized() =>
        Results.Json(
            new { error = new { code = "unauthorized", message = "Authentication required or credentials invalid." } },
            statusCode: StatusCodes.Status401Unauthorized);
}
