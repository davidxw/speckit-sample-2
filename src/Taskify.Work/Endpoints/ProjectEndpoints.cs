using Taskify.ServiceDefaults.Authentication;
using Taskify.Work.Services;

namespace Taskify.Work.Endpoints;

/// <summary>
/// Maps authenticated project list, detail, and creation operations.
/// </summary>
public static class ProjectEndpoints
{
    /// <summary>
    /// Adds the versioned project routes.
    /// </summary>
    /// <param name="app">Application endpoint route builder.</param>
    /// <returns>The same builder for endpoint registration chaining.</returns>
    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/projects", ListProjects);
        app.MapGet("/api/v1/projects/{projectId:guid}", GetProject);
        app.MapPost("/api/v1/projects", CreateProject);
        return app;
    }

    /// <summary>
    /// Returns the current user's project list after session introspection.
    /// </summary>
    private static async Task<IResult> ListProjects(
        HttpContext context,
        IIdentityIntrospectionClient identity,
        ProjectStore projects,
        CancellationToken cancellationToken)
    {
        var authorization = await WorkAuthorization.RequireUserAsync(context, identity, cancellationToken);
        if (authorization.Failure is not null)
        {
            return authorization.Failure;
        }

        return Results.Ok(new { items = projects.List() });
    }

    /// <summary>
    /// Returns one project when it exists.
    /// </summary>
    private static async Task<IResult> GetProject(
        Guid projectId,
        HttpContext context,
        IIdentityIntrospectionClient identity,
        ProjectStore projects,
        CancellationToken cancellationToken)
    {
        var authorization = await WorkAuthorization.RequireUserAsync(context, identity, cancellationToken);
        if (authorization.Failure is not null)
        {
            return authorization.Failure;
        }

        var project = projects.Find(projectId);
        return project is null ? Results.NotFound() : Results.Ok(project);
    }

    /// <summary>
    /// Validates and creates a project without changing state for invalid input.
    /// </summary>
    private static async Task<IResult> CreateProject(
        CreateProjectRequest? request,
        HttpContext context,
        IIdentityIntrospectionClient identity,
        ProjectService projects,
        CancellationToken cancellationToken)
    {
        var authorization = await WorkAuthorization.RequireUserAsync(context, identity, cancellationToken);
        if (authorization.Failure is not null)
        {
            return authorization.Failure;
        }

        if (request is null)
        {
            return ApiError.Validation("name", "Project name is required.");
        }

        if (!projects.TryCreate(request.Name, out var project, out var error))
        {
            return ApiError.Validation("name", error ?? "Project name is invalid.");
        }

        return Results.Created($"/api/v1/projects/{project!.Id}", project);
    }

    private sealed record CreateProjectRequest(string? Name);
}
