using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Taskify.BrowserTests;

/// <summary>
/// Exercises authentication and protected project-list access in a real browser.
/// </summary>
public sealed class AuthenticationAndProjectListTests : PageTest
{
    /// <summary>
    /// Verifies generic login failures, the seeded project list, and sign-out protection.
    /// </summary>
    [RequiresBrowserEnvironment]
    public async Task SignIn_ShowsProjectsAndSignOutProtectsProjectList()
    {
        var baseUrl = Environment.GetEnvironmentVariable("TASKIFY_BROWSER_BASE_URL")!;
        var username = Environment.GetEnvironmentVariable("TASKIFY_BROWSER_USERNAME")!;
        var password = Environment.GetEnvironmentVariable("TASKIFY_BROWSER_PASSWORD")!;

        await Page.GotoAsync(baseUrl);
        await Page.GetByLabel("Username").FillAsync(username);
        await Page.GetByLabel("Password").FillAsync("intentionally-wrong-password");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("username or password is incorrect");

        await Page.GetByLabel("Username").FillAsync(username);
        await Page.GetByLabel("Password").FillAsync(password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();
        await Page.GetByRole(AriaRole.Heading, new() { Name = "Projects" }).WaitForAsync();
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Open project" })).ToHaveCountAsync(3);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Sign out" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Sign in to Taskify" })).ToBeVisibleAsync();
        await Page.GotoAsync($"{baseUrl.TrimEnd('/')}/projects");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Sign in to Taskify" })).ToBeVisibleAsync();
    }
}
