using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Taskify.Web.Models;

namespace Taskify.Web.Services;

/// <summary>
/// Exchanges login credentials with Identity and manages secure BFF cookie sessions.
/// </summary>
public sealed class AuthenticationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly BffSessionStore _sessions;

    /// <summary>
    /// Creates an authentication service backed by Identity and the server-side session store.
    /// </summary>
    /// <param name="httpClientFactory">Configured Identity API clients.</param>
    /// <param name="sessions">Server-side BFF session store.</param>
    public AuthenticationService(IHttpClientFactory httpClientFactory, BffSessionStore sessions)
    {
        _httpClientFactory = httpClientFactory;
        _sessions = sessions;
    }

    /// <summary>
    /// Authenticates credentials and issues a protected cookie containing no bearer token.
    /// </summary>
    /// <param name="context">Incoming login request context.</param>
    /// <param name="userName">Configured login name.</param>
    /// <param name="password">Candidate password.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>True when Identity issued a new session.</returns>
    public async Task<bool> SignInAsync(
        HttpContext context,
        string userName,
        string password,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userName) || userName.Length > 100
            || string.IsNullOrWhiteSpace(password) || password.Length > 1024)
        {
            return false;
        }

        using var response = await _httpClientFactory.CreateClient("identity").PostAsJsonAsync(
            "/api/v1/sessions",
            new { userName, password },
            cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return false;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException("The Identity service could not complete sign-in.");
        }

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken)
            ?? throw new InvalidOperationException("The Identity service returned an invalid sign-in response.");
        if (string.IsNullOrWhiteSpace(result.Token) || result.User is null)
        {
            throw new InvalidOperationException("The Identity service returned an incomplete sign-in response.");
        }

        var user = new UserSummary(result.User.Id, result.User.DisplayName, result.User.Role);
        var sessionId = _sessions.Create(result.Token, user, result.ExpiresAt);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("taskify_session_id", sessionId)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme));
        await context.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = result.ExpiresAt,
                AllowRefresh = false
            });
        return true;
    }

    /// <summary>
    /// Revokes an upstream session and clears the BFF session and cookie.
    /// </summary>
    /// <param name="context">Incoming logout request context.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    public async Task SignOutAsync(HttpContext context, CancellationToken cancellationToken)
    {
        var sessionId = context.User.FindFirstValue("taskify_session_id");
        var session = sessionId is null ? null : _sessions.Find(sessionId);
        if (session is not null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/sessions/current");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
            using var response = await _httpClientFactory.CreateClient("identity").SendAsync(request, cancellationToken);
            if (response.StatusCode is not (HttpStatusCode.NoContent or HttpStatusCode.Unauthorized))
            {
                throw new InvalidOperationException("The Identity service could not complete sign-out.");
            }
        }

        if (sessionId is not null)
        {
            _sessions.Remove(sessionId);
        }

        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private sealed record LoginResponse(string Token, DateTimeOffset ExpiresAt, LoginUser? User);

    private sealed record LoginUser(Guid Id, string DisplayName, string Role);
}
