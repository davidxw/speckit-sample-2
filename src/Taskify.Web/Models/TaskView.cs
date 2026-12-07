using System.Text.Json.Serialization;

namespace Taskify.Web.Models;

/// <summary>
/// Represents a task returned by the Work API.
/// </summary>
/// <param name="Id">Task identifier.</param>
/// <param name="ProjectId">Owning project identifier.</param>
/// <param name="Title">Task title.</param>
/// <param name="Status">Current standard board status.</param>
/// <param name="AssigneeId">Optional assignee.</param>
/// <param name="Version">Concurrency version.</param>
/// <param name="CreatedAt">UTC creation time.</param>
public sealed record TaskView(
    Guid Id,
    Guid ProjectId,
    string Title,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] TaskViewStatus Status,
    Guid? AssigneeId,
    int Version,
    DateTimeOffset CreatedAt);

/// <summary>
/// Represents the four standard task statuses in the API contract.
/// </summary>
public enum TaskViewStatus
{
    /// <summary>The task is queued and not yet started.</summary>
    ToDo,

    /// <summary>The task is actively being worked on.</summary>
    InProgress,

    /// <summary>The task is ready for review.</summary>
    InReview,

    /// <summary>The task is complete.</summary>
    Done
}
