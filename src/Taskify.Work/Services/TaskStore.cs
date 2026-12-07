using Taskify.Work.Domain;

namespace Taskify.Work.Services;

/// <summary>
/// Owns volatile project tasks and performs task creation atomically.
/// </summary>
public sealed class TaskStore
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, List<TaskItem>> _tasksByProject = new();

    /// <summary>
    /// Returns a snapshot of tasks in one project.
    /// </summary>
    /// <param name="projectId">Owning project identifier.</param>
    /// <returns>Tasks ordered by creation time.</returns>
    public IReadOnlyList<TaskItem> List(Guid projectId)
    {
        lock (_gate)
        {
            return _tasksByProject.TryGetValue(projectId, out var tasks)
                ? tasks.OrderBy(task => task.CreatedAt).ToArray()
                : [];
        }
    }

    /// <summary>
    /// Finds a task only when it belongs to the requested project.
    /// </summary>
    /// <param name="projectId">Route project identifier.</param>
    /// <param name="taskId">Task identifier.</param>
    /// <returns>The owned task or null.</returns>
    public TaskItem? Find(Guid projectId, Guid taskId)
    {
        lock (_gate)
        {
            return _tasksByProject.TryGetValue(projectId, out var tasks)
                ? tasks.FirstOrDefault(task => task.Id == taskId)
                : null;
        }
    }

    /// <summary>
    /// Adds a task to its owning project after validation.
    /// </summary>
    /// <param name="task">Valid task item.</param>
    public void Add(TaskItem task)
    {
        lock (_gate)
        {
            if (!_tasksByProject.TryGetValue(task.ProjectId, out var tasks))
            {
                tasks = [];
                _tasksByProject.Add(task.ProjectId, tasks);
            }

            tasks.Add(task);
        }
    }
}
