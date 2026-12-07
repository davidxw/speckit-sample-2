using Taskify.Work.Domain;

namespace Taskify.Work.Services;

/// <summary>
/// Owns the volatile project collection for one Work process.
/// </summary>
public sealed class ProjectStore
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, Project> _projects = new();

    /// <summary>
    /// Seeds three sample projects when a Work process starts.
    /// </summary>
    public ProjectStore()
    {
        AddSeed("Product Launch");
        AddSeed("Engineering Roadmap");
        AddSeed("Customer Experience");
    }

    /// <summary>
    /// Returns a stable snapshot of all projects.
    /// </summary>
    /// <returns>Projects ordered by creation time.</returns>
    public IReadOnlyList<Project> List()
    {
        lock (_gate)
        {
            return _projects.Values.OrderBy(project => project.CreatedAt).ToArray();
        }
    }

    /// <summary>
    /// Finds a project by ID.
    /// </summary>
    /// <param name="projectId">Project identifier.</param>
    /// <returns>The project or null.</returns>
    public Project? Find(Guid projectId)
    {
        lock (_gate)
        {
            return _projects.GetValueOrDefault(projectId);
        }
    }

    /// <summary>
    /// Adds a validated project to the process-local store.
    /// </summary>
    /// <param name="project">Valid project.</param>
    public void Add(Project project)
    {
        lock (_gate)
        {
            _projects.Add(project.Id, project);
        }
    }

    private void AddSeed(string name)
    {
        var project = new Project(Guid.NewGuid(), name, DateTimeOffset.UtcNow);
        _projects.Add(project.Id, project);
    }
}
