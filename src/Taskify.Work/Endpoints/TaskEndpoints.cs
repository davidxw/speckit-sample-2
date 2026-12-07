using Taskify.ServiceDefaults.Authentication;
using Taskify.Work.Domain;
using Taskify.Work.Services;

namespace Taskify.Work.Endpoints;

/// <summary>
/// Maps authenticated task list, detail, and creation operations.
/// </summary>
public static class TaskEndpoints
{
    /// <summary>
    /// Adds the task routes scoped to their owning project.
    /// </summary>
    /// <param name="app">Application endpoint route builder.</param>
    /// <returns>The same builder for endpoint registration chaining.</returns>
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/projects/{projectId:guid}/tasks", ListTasks);
        app.MapGet("/api/v1/projects/{projectId:guid}/tasks/{taskId:guid}", GetTask);
        app.MapPost("/api/v1/projects/{projectId:guid}/tasks", CreateTask);
        return app;
    }

    /// <summary>
    /// Returns all current tasks for an existing project.
    /// </summary>
    private static async Task<IResult> ListTasks(
        Guid projectId,
        HttpContext context,
        IIdentityIntrospectionClient identity,
        ProjectStore projects,
        TaskStore tasks,
        CancellationToken cancellationToken)
    {
        var authorization = await WorkAuthorization.RequireUserAsync(context, identity, cancellationToken);
        if (authorization.Failure is not null)
        {
            return authorization.Failure;
        }

        return projects.Find(projectId) is null
            ? Results.NotFound()
            : Results.Ok(new { items = tasks.List(projectId) });
    }

    /// <summary>
    /// Returns a task only when it belongs to the project in the route.
    /// </summary>
    private static async Task<IResult> GetTask(
        Guid projectId,
        Guid taskId,
        HttpContext context,
        IIdentityIntrospectionClient identity,
        ProjectStore projects,
        TaskStore tasks,
        CancellationToken cancellationToken)
    {
        var authorization = await WorkAuthorization.RequireUserAsync(context, identity, cancellationToken);
        if (authorization.Failure is not null)
        {
            return authorization.Failure;
        }

        if (projects.Find(projectId) is null)
        {
            return Results.NotFound();
        }

        var task = tasks.Find(projectId, taskId);
        return task is null ? Results.NotFound() : Results.Ok(task);
    }

    /// <summary>
    /// Validates and creates a new task in the project's To Do column.
    /// </summary>
    private static async Task<IResult> CreateTask(
        Guid projectId,
        CreateTaskRequest? request,
        HttpContext context,
        IIdentityIntrospectionClient identity,
        ProjectStore projects,
        TaskStore tasks,
        CancellationToken cancellationToken)
    {
        var authorization = await WorkAuthorization.RequireUserAsync(context, identity, cancellationToken);
        if (authorization.Failure is not null)
        {
            return authorization.Failure;
        }

        if (projects.Find(projectId) is null)
        {
            return Results.NotFound();
        }

        string? error = null;
        if (request is null
            || !TaskItem.TryCreate(projectId, request.Title, DateTimeOffset.UtcNow, out var task, out error))
        {
            return ApiError.Validation("title", error ?? "Task title is required.");
        }

        tasks.Add(task!);
        return Results.Created(
            $"/api/v1/projects/{projectId}/tasks/{task!.Id}",
            task);
    }

    private sealed record CreateTaskRequest(string? Title);
}
