using System.Text.Json.Serialization;

namespace Taskify.Work.Domain;

/// <summary>
/// Represents one task owned by a project and positioned in exactly one board column.
/// </summary>
/// <param name="Id">Unique task identifier.</param>
/// <param name="ProjectId">Owning project identifier.</param>
/// <param name="Title">Trimmed, nonblank task title.</param>
/// <param name="Status">Current standard Kanban column.</param>
/// <param name="AssigneeId">Optional configured user identifier.</param>
/// <param name="Version">Positive optimistic-concurrency version.</param>
/// <param name="CreatedAt">UTC server creation time.</param>
public sealed record TaskItem(
    Guid Id,
    Guid ProjectId,
    string Title,
    TaskStatus Status,
    Guid? AssigneeId,
    int Version,
    DateTimeOffset CreatedAt)
{
    /// <summary>
    /// Validates and creates a task in the initial To Do column.
    /// </summary>
    /// <param name="projectId">Owning project identifier.</param>
    /// <param name="title">Candidate task title.</param>
    /// <param name="createdAt">Server-supplied UTC creation time.</param>
    /// <param name="task">Created task on success; otherwise null.</param>
    /// <param name="error">Safe validation detail on failure.</param>
    /// <returns>True when the title is valid.</returns>
    public static bool TryCreate(
        Guid projectId,
        string? title,
        DateTimeOffset createdAt,
        out TaskItem? task,
        out string? error)
    {
        var normalized = title?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            task = null;
            error = "Task title is required.";
            return false;
        }

        if (normalized.Length > 200)
        {
            task = null;
            error = "Task title must be at most 200 characters.";
            return false;
        }

        task = new TaskItem(Guid.NewGuid(), projectId, normalized, TaskStatus.ToDo, null, 1, createdAt);
        error = null;
        return true;
    }
}

/// <summary>
/// Enumerates the only supported board columns in display order.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TaskStatus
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

/// <summary>
/// Exposes the standard board-column order.
/// </summary>
public static class TaskBoardColumns
{
    /// <summary>
    /// Gets the four status columns in the required display order.
    /// </summary>
    public static IReadOnlyList<TaskStatus> All { get; } =
        Array.AsReadOnly([TaskStatus.ToDo, TaskStatus.InProgress, TaskStatus.InReview, TaskStatus.Done]);
}
