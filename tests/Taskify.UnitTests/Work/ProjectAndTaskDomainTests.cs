using Taskify.Work.Domain;
using BoardStatus = Taskify.Work.Domain.TaskStatus;

namespace Taskify.UnitTests.Work;

/// <summary>
/// Verifies domain-level text validation, task defaults, and board column ordering.
/// </summary>
public sealed class ProjectAndTaskDomainTests
{
    /// <summary>
    /// Accepts trimmed project names through the limit and rejects blank or oversized values.
    /// </summary>
    [Theory]
    [InlineData("  Alpha  ", true, "Alpha")]
    [InlineData(" ", false, null)]
    [InlineData("x", true, "x")]
    public void ProjectName_IsTrimmedAndValidated(string name, bool expectedValid, string? expectedName)
    {
        var valid = Project.TryCreate(name, out var project, out _);

        Assert.Equal(expectedValid, valid);
        Assert.Equal(expectedName, project?.Name);
    }

    /// <summary>
    /// Enforces the 100-character project-name boundary.
    /// </summary>
    [Fact]
    public void ProjectName_RejectsMoreThanOneHundredCharacters()
    {
        Assert.True(Project.TryCreate(new string('p', 100), out _, out _));
        Assert.False(Project.TryCreate(new string('p', 101), out _, out _));
    }

    /// <summary>
    /// Creates new tasks in To Do with an initial version and a server timestamp.
    /// </summary>
    [Fact]
    public void TaskCreation_SetsInitialStatusVersionAndTimestamp()
    {
        var createdAt = DateTimeOffset.UtcNow;

        var valid = TaskItem.TryCreate(Guid.NewGuid(), "  Draft plan  ", createdAt, out var task, out _);

        Assert.True(valid);
        Assert.NotNull(task);
        Assert.Equal("Draft plan", task.Title);
        Assert.Equal(BoardStatus.ToDo, task.Status);
        Assert.Null(task.AssigneeId);
        Assert.Equal(1, task.Version);
        Assert.Equal(createdAt, task.CreatedAt);
    }

    /// <summary>
    /// Enforces the trimmed task-title boundary and nonblank requirement.
    /// </summary>
    [Fact]
    public void TaskTitle_RejectsBlankAndMoreThanTwoHundredCharacters()
    {
        Assert.False(TaskItem.TryCreate(Guid.NewGuid(), " \t ", DateTimeOffset.UtcNow, out _, out _));
        Assert.True(TaskItem.TryCreate(Guid.NewGuid(), new string('t', 200), DateTimeOffset.UtcNow, out _, out _));
        Assert.False(TaskItem.TryCreate(Guid.NewGuid(), new string('t', 201), DateTimeOffset.UtcNow, out _, out _));
    }

    /// <summary>
    /// Provides exactly the four board columns in the required order.
    /// </summary>
    [Fact]
    public void BoardColumns_AreOrderedAndComplete()
    {
        Assert.Equal(
            [BoardStatus.ToDo, BoardStatus.InProgress, BoardStatus.InReview, BoardStatus.Done],
            TaskBoardColumns.All);
    }
}
