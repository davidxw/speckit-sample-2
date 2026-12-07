using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Taskify.IntegrationTests.TestSupport;

namespace Taskify.IntegrationTests.Work;

/// <summary>
/// Covers project/task creation, route ownership, validation, and unauthorized access.
/// </summary>
public sealed class ProjectAndTaskCreationTests : IClassFixture<WorkApplicationFactory>
{
    private readonly HttpClient _client;

    /// <summary>
    /// Creates a Work API client with a deterministic test session validator.
    /// </summary>
    public ProjectAndTaskCreationTests(WorkApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    /// <summary>
    /// Protects project reads and returns the three initial sample projects to valid sessions.
    /// </summary>
    [Fact]
    public async Task ProjectList_RequiresAuthenticationAndContainsThreeSeeds()
    {
        using var denied = await _client.GetAsync("/api/v1/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);

        using var request = AuthenticatedRequest(HttpMethod.Get, "/api/v1/projects");
        using var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var projects = json.RootElement.GetProperty("items");
        Assert.Equal(3, projects.GetArrayLength());

        var projectId = projects[0].GetProperty("id").GetGuid();
        using var detailRequest = AuthenticatedRequest(HttpMethod.Get, $"/api/v1/projects/{projectId}");
        using var detailResponse = await _client.SendAsync(detailRequest);
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        using var details = await JsonDocument.ParseAsync(await detailResponse.Content.ReadAsStreamAsync());
        Assert.Equal(projectId, details.RootElement.GetProperty("id").GetGuid());
    }

    /// <summary>
    /// Rejects invalid names without creating records and creates trimmed projects and To Do tasks.
    /// </summary>
    [Fact]
    public async Task ProjectAndTaskCreation_ValidatesInputsAndPersistsWithinTheProcess()
    {
        foreach (var name in new[] { " ", new string('p', 101) })
        {
            using var invalidProject = AuthenticatedRequest(HttpMethod.Post, "/api/v1/projects");
            invalidProject.Content = JsonContent.Create(new { name });
            using var invalidResponse = await _client.SendAsync(invalidProject);
            Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        }

        using var createProject = AuthenticatedRequest(HttpMethod.Post, "/api/v1/projects");
        createProject.Content = JsonContent.Create(new { name = "  Launch Plan  " });
        using var projectResponse = await _client.SendAsync(createProject);
        Assert.Equal(HttpStatusCode.Created, projectResponse.StatusCode);
        using var projectJson = await JsonDocument.ParseAsync(await projectResponse.Content.ReadAsStreamAsync());
        var projectId = projectJson.RootElement.GetProperty("id").GetGuid();
        Assert.Equal("Launch Plan", projectJson.RootElement.GetProperty("name").GetString());

        foreach (var title in new[] { "\t", new string('t', 201) })
        {
            using var invalidTask = AuthenticatedRequest(HttpMethod.Post, $"/api/v1/projects/{projectId}/tasks");
            invalidTask.Content = JsonContent.Create(new { title });
            using var invalidResponse = await _client.SendAsync(invalidTask);
            Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        }

        using var createTask = AuthenticatedRequest(HttpMethod.Post, $"/api/v1/projects/{projectId}/tasks");
        createTask.Content = JsonContent.Create(new { title = "  Prepare release  " });
        using var taskResponse = await _client.SendAsync(createTask);
        Assert.Equal(HttpStatusCode.Created, taskResponse.StatusCode);
        using var taskJson = await JsonDocument.ParseAsync(await taskResponse.Content.ReadAsStreamAsync());
        Assert.Equal(projectId, taskJson.RootElement.GetProperty("projectId").GetGuid());
        Assert.Equal("Prepare release", taskJson.RootElement.GetProperty("title").GetString());
        Assert.Equal("ToDo", taskJson.RootElement.GetProperty("status").GetString());
        Assert.Equal(1, taskJson.RootElement.GetProperty("version").GetInt32());

        using var listTasks = AuthenticatedRequest(HttpMethod.Get, $"/api/v1/projects/{projectId}/tasks");
        using var listResponse = await _client.SendAsync(listTasks);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var listed = await JsonDocument.ParseAsync(await listResponse.Content.ReadAsStreamAsync());
        Assert.Single(listed.RootElement.GetProperty("items").EnumerateArray());
    }

    /// <summary>
    /// Rejects a task under a project that does not exist.
    /// </summary>
    [Fact]
    public async Task TaskCreation_RejectsUnknownProjectWithoutMutation()
    {
        using var request = AuthenticatedRequest(HttpMethod.Post, $"/api/v1/projects/{Guid.NewGuid()}/tasks");
        request.Content = JsonContent.Create(new { title = "Orphan task" });

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static HttpRequestMessage AuthenticatedRequest(HttpMethod method, string uri)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "valid-test-session");
        return request;
    }
}
