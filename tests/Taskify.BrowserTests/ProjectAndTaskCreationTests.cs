using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Taskify.BrowserTests;

/// <summary>
/// Exercises project and task creation through a real browser against a running Taskify app.
/// </summary>
public sealed class ProjectAndTaskCreationTests : PageTest
{
    /// <summary>
    /// Signs in and creates a project and task, verifying the task appears in To Do.
    /// Configure TASKIFY_BROWSER_BASE_URL, TASKIFY_BROWSER_USERNAME, and
    /// TASKIFY_BROWSER_PASSWORD to run this test against a provisioned app.
    /// </summary>
    [RequiresBrowserEnvironment]
    public async Task SignedInUser_CanCreateProjectAndTask()
    {
        var baseUrl = Environment.GetEnvironmentVariable("TASKIFY_BROWSER_BASE_URL")
            ?? throw new InvalidOperationException("Set TASKIFY_BROWSER_BASE_URL.");
        var username = Environment.GetEnvironmentVariable("TASKIFY_BROWSER_USERNAME")
            ?? throw new InvalidOperationException("Set TASKIFY_BROWSER_USERNAME.");
        var password = Environment.GetEnvironmentVariable("TASKIFY_BROWSER_PASSWORD")
            ?? throw new InvalidOperationException("Set TASKIFY_BROWSER_PASSWORD.");

        await Page.GotoAsync(baseUrl);
        await Page.GetByLabel("Username").FillAsync(username);
        await Page.GetByLabel("Password").FillAsync(password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();

        await Page.GetByLabel("Project name").FillAsync("   ");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Create project" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Check the entered values");

        await Page.GetByLabel("Project name").FillAsync($"Browser project {Guid.NewGuid():N}");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Create project" }).ClickAsync();
        await Page.GetByRole(AriaRole.Link, new() { Name = "Open project" }).Last.ClickAsync();
        await Page.GetByLabel("Task title").FillAsync("   ");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Create task" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Check the entered values");
        await Expect(Page.GetByText("Browser-created task")).ToHaveCountAsync(0);

        await Page.GetByLabel("Task title").FillAsync("Browser-created task");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Create task" }).ClickAsync();

        await Expect(Page.GetByText("Browser-created task")).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "To Do" })).ToBeVisibleAsync();
    }

}
