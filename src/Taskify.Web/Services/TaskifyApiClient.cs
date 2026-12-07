using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Taskify.Web.Models;

namespace Taskify.Web.Services;

/// <summary>
/// Calls the Work API using only server-held bearer tokens from the BFF session store.
/// </summary>
public sealed class TaskifyApiClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly BffSessionStore _sessions;

    /// <summary>
    /// Creates the Work API client.
    /// </summary>
    /// <param name="httpClientFactory">Configured Work API clients.</param>
    /// <param name="sessions">Server-side BFF session store.</param>
    public TaskifyApiClient(IHttpClientFactory httpClientFactory, BffSessionStore sessions)
    {
        _httpClientFactory = httpClientFactory;
        _sessions = sessions;
    }

    /// <summary>
    /// Returns all projects visible to a signed-in user.
    /// </summary>
    /// <param name="sessionId">Authenticated BFF session key.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>Projects returned by Work.</returns>
    public async Task<IReadOnlyList<ProjectView>> GetProjectsAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/v1/projects", sessionId, null, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<ItemList<ProjectView>>(cancellationToken)
            ?? throw new ApiRequestException("The Work service returned an invalid project list.");
        return result.Items;
    }

    /// <summary>
    /// Creates a project with a user-supplied name.
    /// </summary>
    /// <param name="sessionId">Authenticated BFF session key.</param>
    /// <param name="name">Candidate project name.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The created project.</returns>
    public async Task<ProjectView> CreateProjectAsync(
        string sessionId,
        string name,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Post,
            "/api/v1/projects",
            sessionId,
            new { name },
            cancellationToken);
        return await ReadRequiredAsync<ProjectView>(response, cancellationToken);
    }

    /// <summary>
    /// Returns one project when it exists.
    /// </summary>
    /// <param name="sessionId">Authenticated BFF session key.</param>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The selected project.</returns>
    public async Task<ProjectView> GetProjectAsync(
        string sessionId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Get,
            $"/api/v1/projects/{projectId}",
            sessionId,
            null,
            cancellationToken);
        return await ReadRequiredAsync<ProjectView>(response, cancellationToken);
    }

    /// <summary>
    /// Returns all current tasks for a project.
    /// </summary>
    /// <param name="sessionId">Authenticated BFF session key.</param>
    /// <param name="projectId">Owning project ID.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>Tasks ordered by creation time.</returns>
    public async Task<IReadOnlyList<TaskView>> GetTasksAsync(
        string sessionId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Get,
            $"/api/v1/projects/{projectId}/tasks",
            sessionId,
            null,
            cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<ItemList<TaskView>>(cancellationToken)
            ?? throw new ApiRequestException("The Work service returned an invalid task list.");
        return result.Items;
    }

    /// <summary>
    /// Creates a task in the project's To Do column.
    /// </summary>
    /// <param name="sessionId">Authenticated BFF session key.</param>
    /// <param name="projectId">Owning project identifier.</param>
    /// <param name="title">Candidate task title.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The created task.</returns>
    public async Task<TaskView> CreateTaskAsync(
        string sessionId,
        Guid projectId,
        string title,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Post,
            $"/api/v1/projects/{projectId}/tasks",
            sessionId,
            new { title },
            cancellationToken);
        return await ReadRequiredAsync<TaskView>(response, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        string sessionId,
        object? body,
        CancellationToken cancellationToken)
    {
        var session = _sessions.Find(sessionId)
            ?? throw new ApiRequestException("Your session has expired. Sign in again.", HttpStatusCode.Unauthorized);
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        var response = await _httpClientFactory.CreateClient("work").SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var statusCode = response.StatusCode;
            response.Dispose();
            throw new ApiRequestException(
                statusCode == HttpStatusCode.Unauthorized
                    ? "Your session is no longer valid. Sign in again."
                    : statusCode == HttpStatusCode.BadRequest
                        ? "Check the entered values and try again."
                        : "The requested change could not be saved.",
                statusCode);
        }

        return response;
    }

    private static async Task<T> ReadRequiredAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
                ?? throw new ApiRequestException("The Work service returned an invalid response.");
        }
        catch (JsonException exception)
        {
            throw new ApiRequestException("The Work service returned an invalid response.", exception);
        }
    }

    private sealed record ItemList<T>(IReadOnlyList<T> Items);
}

/// <summary>
/// Represents a safe, user-facing Work API failure.
/// </summary>
public sealed class ApiRequestException : Exception
{
    /// <summary>
    /// Initializes a Work API failure with a non-sensitive message and optional status.
    /// </summary>
    /// <param name="message">Safe message for the UI.</param>
    /// <param name="statusCode">HTTP status associated with the failure.</param>
    public ApiRequestException(string message, HttpStatusCode? statusCode = null)
        : base(message)
    {
        StatusCode = statusCode;
    }

    /// <summary>
    /// Initializes a response parsing failure.
    /// </summary>
    /// <param name="message">Safe message for the UI.</param>
    /// <param name="innerException">Invalid response detail for diagnostics.</param>
    public ApiRequestException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Gets the HTTP status when the service returned one.
    /// </summary>
    public HttpStatusCode? StatusCode { get; }
}
