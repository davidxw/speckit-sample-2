namespace Taskify.Web.Models;

/// <summary>
/// Represents a project returned by the Work API.
/// </summary>
/// <param name="Id">Project identifier.</param>
/// <param name="Name">Project name.</param>
/// <param name="CreatedAt">UTC creation time.</param>
public sealed record ProjectView(Guid Id, string Name, DateTimeOffset CreatedAt);
