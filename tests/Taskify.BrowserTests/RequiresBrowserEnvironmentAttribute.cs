namespace Taskify.BrowserTests;

/// <summary>
/// Skips live-browser tests unless a provisioned app and ephemeral account are supplied.
/// </summary>
public sealed class RequiresBrowserEnvironmentAttribute : FactAttribute
{
    /// <summary>
    /// Requires the browser URL and account credentials before scheduling a browser test.
    /// </summary>
    public RequiresBrowserEnvironmentAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TASKIFY_BROWSER_BASE_URL"))
            || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TASKIFY_BROWSER_USERNAME"))
            || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TASKIFY_BROWSER_PASSWORD")))
        {
            Skip = "Set TASKIFY_BROWSER_BASE_URL, TASKIFY_BROWSER_USERNAME, and TASKIFY_BROWSER_PASSWORD to run live browser tests.";
        }
    }
}
