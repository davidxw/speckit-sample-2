using Taskify.Work.Domain;

namespace Taskify.Work.Services;

/// <summary>
/// Applies project creation rules before changing the project store.
/// </summary>
public sealed class ProjectService
{
    private readonly ProjectStore _store;

    /// <summary>
    /// Creates a project service for the Work-owned store.
    /// </summary>
    /// <param name="store">Process-local project store.</param>
    public ProjectService(ProjectStore store)
    {
        _store = store;
    }

    /// <summary>
    /// Validates a project name and adds the project only when it is valid.
    /// </summary>
    /// <param name="name">Candidate project name.</param>
    /// <param name="project">Created project on success.</param>
    /// <param name="error">Safe validation detail on failure.</param>
    /// <returns>True when the project was created.</returns>
    public bool TryCreate(string? name, out Project? project, out string? error)
    {
        if (!Project.TryCreate(name, out project, out error))
        {
            return false;
        }

        _store.Add(project!);
        return true;
    }
}
