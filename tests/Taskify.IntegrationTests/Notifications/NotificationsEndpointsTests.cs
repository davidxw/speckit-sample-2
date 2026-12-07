using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Taskify.IntegrationTests.TestSupport;

namespace Taskify.IntegrationTests.Notifications;

/// <summary>
/// Verifies the authenticated notifications contract is empty and denies anonymous access.
/// </summary>
public sealed class NotificationsEndpointsTests : IClassFixture<NotificationsApplicationFactory>
{
    private readonly HttpClient _client;

    /// <summary>
    /// Creates an isolated Notifications API client.
    /// </summary>
    public NotificationsEndpointsTests(NotificationsApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    /// <summary>
    /// Returns an empty collection only for a valid user session.
    /// </summary>
    [Fact]
    public async Task Notifications_RequiresAuthenticationAndReturnsEmptyCollection()
    {
        using var denied = await _client.GetAsync("/api/v1/notifications");
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/notifications");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "valid-test-session");
        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Empty(json.RootElement.GetProperty("items").EnumerateArray());
    }
}
