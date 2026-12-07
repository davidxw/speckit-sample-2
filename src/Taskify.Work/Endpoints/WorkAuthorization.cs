using System.Net;
using System.Net.Http.Headers;
using Taskify.ServiceDefaults.Authentication;

namespace Taskify.Work.Endpoints;

/// <summary>
/// Authenticates Work API calls through the Identity service boundary.
/// </summary>
internal static class WorkAuthorization
{
    /// <summary>
    /// Requires a valid user bearer session and reports Identity outages as 503.
    /// </summary>
    /// <param name="context">Incoming HTTP request.</param>
    /// <param name="identity">Identity introspection client.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>Authenticated user and no failure, or a failure response.</returns>
    public static async Task<AuthorizationResult> RequireUserAsync(
        HttpContext context,
        IIdentityIntrospectionClient identity,
        CancellationToken cancellationToken)
    {
        if (!AuthenticationHeaderValue.TryParse(context.Request.Headers.Authorization, out var header)
            || !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(header.Parameter)
            || header.Parameter.Length > 512)
        {
            return new AuthorizationResult(null, ApiError.Unauthorized());
        }

        try
        {
            var user = await identity.ValidateSessionAsync(header.Parameter, cancellationToken);
            return user is null
                ? new AuthorizationResult(null, ApiError.Unauthorized())
                : new AuthorizationResult(user, null);
        }
        catch (IdentityServiceUnavailableException)
        {
            return new AuthorizationResult(null, ApiError.ServiceUnavailable());
        }
    }

    /// <summary>
    /// Carries the validated user or a terminal API response.
    /// </summary>
    /// <param name="User">Validated caller identity.</param>
    /// <param name="Failure">Response when authentication cannot continue.</param>
    public sealed record AuthorizationResult(AuthenticatedUser? User, IResult? Failure);
}

/// <summary>
/// Builds stable API error responses for Work routes.
/// </summary>
internal static class ApiError
{
    /// <summary>
    /// Returns a validation failure with the affected field name.
    /// </summary>
    /// <param name="field">Contract field name.</param>
    /// <param name="message">Safe validation detail.</param>
    /// <returns>A 400 JSON response.</returns>
    public static IResult Validation(string field, string message) =>
        Results.Json(
            new
            {
                error = new
                {
                    code = "validation_error",
                    message,
                    fields = new Dictionary<string, string> { [field] = message }
                }
            },
            statusCode: StatusCodes.Status400BadRequest);

    /// <summary>
    /// Returns a generic unauthorized response.
    /// </summary>
    /// <returns>A 401 JSON response.</returns>
    public static IResult Unauthorized() =>
        Results.Json(
            new { error = new { code = "unauthorized", message = "Authentication required or credentials invalid." } },
            statusCode: StatusCodes.Status401Unauthorized);

    /// <summary>
    /// Returns a service dependency failure without disclosing internal details.
    /// </summary>
    /// <returns>A 503 JSON response.</returns>
    public static IResult ServiceUnavailable() =>
        Results.Json(
            new { error = new { code = "service_unavailable", message = "A required service is unavailable." } },
            statusCode: (int)HttpStatusCode.ServiceUnavailable);
}
