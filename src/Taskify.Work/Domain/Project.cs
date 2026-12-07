namespace Taskify.Work.Domain;

/// <summary>
/// Represents a named collection of tasks with a server-generated identity and creation time.
/// </summary>
/// <param name="Id">Unique project identifier.</param>
/// <param name="Name">Trimmed project name, at most 100 characters.</param>
/// <param name="CreatedAt">UTC server creation time.</param>
public sealed record Project(Guid Id, string Name, DateTimeOffset CreatedAt)
{
    /// <summary>
    /// Validates and creates a project from a user-supplied name.
    /// </summary>
    /// <param name="name">Candidate project name.</param>
    /// <param name="project">Created project on success; otherwise null.</param>
    /// <param name="error">Safe validation detail on failure.</param>
    /// <returns>True when the name is valid.</returns>
    public static bool TryCreate(string? name, out Project? project, out string? error)
    {
        var normalized = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            project = null;
            error = "Project name is required.";
            return false;
        }

        if (normalized.Length > 100)
        {
            project = null;
            error = "Project name must be at most 100 characters.";
            return false;
        }

        project = new Project(Guid.NewGuid(), normalized, DateTimeOffset.UtcNow);
        error = null;
        return true;
    }
}
