using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Taskify.IntegrationTests.TestSupport;

namespace Taskify.IntegrationTests.Identity;

/// <summary>
/// Exercises Identity login, user access, revocation, and protected introspection.
/// </summary>
public sealed class AuthenticationEndpointsTests : IClassFixture<IdentityApplicationFactory>
{
    private readonly HttpClient _client;

    /// <summary>
    /// Creates an isolated HTTP client for the Identity API.
    /// </summary>
    public AuthenticationEndpointsTests(IdentityApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    /// <summary>
    /// Issues sessions only for valid credentials and keeps credential failures generic.
    /// </summary>
    [Fact]
    public async Task Login_ValidAndInvalidCredentialsHaveExpectedResponses()
    {
        using var success = await _client.PostAsJsonAsync("/api/v1/sessions", new
        {
            userName = "member1",
            password = IdentityTestConfiguration.Password
        });
        Assert.Equal(HttpStatusCode.Created, success.StatusCode);

        using var successJson = await JsonDocument.ParseAsync(await success.Content.ReadAsStreamAsync());
        var token = successJson.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("The successful login did not return a token.");
        Assert.Equal("ProductManager", successJson.RootElement.GetProperty("user").GetProperty("role").GetString());

        using var users = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users");
        users.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var usersResponse = await _client.SendAsync(users);
        Assert.Equal(HttpStatusCode.OK, usersResponse.StatusCode);
        using var usersJson = await JsonDocument.ParseAsync(await usersResponse.Content.ReadAsStreamAsync());
        Assert.Equal(5, usersJson.RootElement.GetProperty("items").GetArrayLength());

        using var wrongPassword = await _client.PostAsJsonAsync("/api/v1/sessions", new
        {
            userName = "member1",
            password = "wrong-password"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        var error = await wrongPassword.Content.ReadAsStringAsync();
        Assert.Contains("credentials invalid", error, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("member1", error, StringComparison.Ordinal);
    }

    /// <summary>
    /// Requires the separate service credential for introspection and revokes signed-out sessions.
    /// </summary>
    [Fact]
    public async Task SignOut_RevokesSessionAndIntrospectionRequiresServiceCredential()
    {
        using var login = await _client.PostAsJsonAsync("/api/v1/sessions", new
        {
            userName = "member2",
            password = IdentityTestConfiguration.Password
        });
        using var loginJson = await JsonDocument.ParseAsync(await login.Content.ReadAsStreamAsync());
        var token = loginJson.RootElement.GetProperty("token").GetString()!;

        using var deniedIntrospection = await _client.PostAsJsonAsync(
            "/api/v1/internal/session-introspection", new { token });
        Assert.Equal(HttpStatusCode.Unauthorized, deniedIntrospection.StatusCode);

        using var validIntrospection = new HttpRequestMessage(HttpMethod.Post, "/api/v1/internal/session-introspection")
        {
            Content = JsonContent.Create(new { token })
        };
        validIntrospection.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", IdentityTestConfiguration.ServiceCredential);
        using var active = await _client.SendAsync(validIntrospection);
        Assert.Equal(HttpStatusCode.OK, active.StatusCode);

        using var signOut = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/sessions/current");
        signOut.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var signedOut = await _client.SendAsync(signOut);
        Assert.Equal(HttpStatusCode.NoContent, signedOut.StatusCode);

        using var revokedIntrospection = new HttpRequestMessage(HttpMethod.Post, "/api/v1/internal/session-introspection")
        {
            Content = JsonContent.Create(new { token })
        };
        revokedIntrospection.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", IdentityTestConfiguration.ServiceCredential);
        using var inactive = await _client.SendAsync(revokedIntrospection);
        Assert.Equal(HttpStatusCode.OK, inactive.StatusCode);
        using var inactiveJson = await JsonDocument.ParseAsync(await inactive.Content.ReadAsStreamAsync());
        Assert.False(inactiveJson.RootElement.GetProperty("active").GetBoolean());

        using var users = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users");
        users.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var denied = await _client.SendAsync(users);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
    }
}

/// <summary>
/// Verifies Identity rejects sessions after their configured expiry time.
/// </summary>
public sealed class ExpiredSessionTests
{
    /// <summary>
    /// Expires a valid session using a controlled clock and confirms protected reads are denied.
    /// </summary>
    [Fact]
    public async Task ExpiredSession_CannotAccessProtectedUsers()
    {
        var clock = new ManualTimeProvider(DateTimeOffset.UtcNow);
        using var factory = new IdentityApplicationFactory { SessionTimeProvider = clock };
        using var client = factory.CreateClient();

        using var login = await client.PostAsJsonAsync("/api/v1/sessions", new
        {
            userName = "member1",
            password = IdentityTestConfiguration.Password
        });
        using var json = await JsonDocument.ParseAsync(await login.Content.ReadAsStreamAsync());
        var token = json.RootElement.GetProperty("token").GetString()!;
        clock.Advance(TimeSpan.FromMinutes(16));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public ManualTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan amount) => _now = _now.Add(amount);
    }
}
