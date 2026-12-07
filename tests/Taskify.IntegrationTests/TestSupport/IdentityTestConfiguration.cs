using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Security.Cryptography;
using Taskify.Identity;
using Taskify.Notifications;
using Taskify.ServiceDefaults.Authentication;
using Taskify.Work;

namespace Taskify.IntegrationTests.TestSupport;

/// <summary>
/// Creates isolated, ephemeral Identity configuration for integration tests.
/// </summary>
public static class IdentityTestConfiguration
{
    /// <summary>
    /// Test-only password used by an in-memory account set; no production credential is stored.
    /// </summary>
    public static string Password { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));

    /// <summary>
    /// Test-only service credential for session-introspection requests.
    /// </summary>
    public static string ServiceCredential { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    private static readonly Lazy<Dictionary<string, string?>> Settings = new(CreateSettingsCore);

    /// <summary>
    /// Installs five isolated test identities in the process environment before a test host starts.
    /// </summary>
    public static void InitializeEnvironment()
    {
        foreach (var (key, value) in Settings.Value)
        {
            Environment.SetEnvironmentVariable(key.Replace(":", "__"), value);
        }

        Environment.SetEnvironmentVariable("IdentityService__Credential", ServiceCredential);
        Environment.SetEnvironmentVariable("IdentityService__BaseAddress", "http://identity.test");
    }

    private static Dictionary<string, string?> CreateSettingsCore()
    {
        var values = new Dictionary<string, string?>
        {
            ["Identity:ServiceCredential"] = ServiceCredential,
            ["Identity:SessionLifetimeMinutes"] = "1"
        };
        var hasher = new PasswordHasher<object>();

        for (var index = 0; index < 5; index++)
        {
            var user = new object();
            var prefix = $"Identity:Users:{index}:";
            values[$"{prefix}Id"] = Guid.NewGuid().ToString();
            values[$"{prefix}UserName"] = $"member{index + 1}";
            values[$"{prefix}DisplayName"] = $"Team Member {index + 1}";
            values[$"{prefix}Role"] = index == 0 ? "ProductManager" : "Engineer";
            values[$"{prefix}PasswordHash"] = hasher.HashPassword(user, Password);
        }

        return values;
    }
}

/// <summary>
/// Configures the Identity application with runtime-generated test accounts.
/// </summary>
public sealed class IdentityApplicationFactory : WebApplicationFactory<IdentityAppMarker>
{
    /// <summary>
    /// Gets or sets the test clock used for session expiry checks.
    /// </summary>
    public TimeProvider SessionTimeProvider { get; set; } = TimeProvider.System;

    /// <summary>
    /// Creates an Identity test host with runtime-generated test accounts.
    /// </summary>
    public IdentityApplicationFactory()
    {
        IdentityTestConfiguration.InitializeEnvironment();
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton(SessionTimeProvider);
        });
    }
}

/// <summary>
/// Configures Work with an isolated session validator instead of a running Identity process.
/// </summary>
public sealed class WorkApplicationFactory : WebApplicationFactory<WorkAppMarker>
{
    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        IdentityTestConfiguration.InitializeEnvironment();
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IIdentityIntrospectionClient>();
            services.AddSingleton<IIdentityIntrospectionClient, TestIdentityIntrospectionClient>();
        });
    }
}

/// <summary>
/// Configures Notifications with an isolated session validator.
/// </summary>
public sealed class NotificationsApplicationFactory : WebApplicationFactory<NotificationsAppMarker>
{
    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        IdentityTestConfiguration.InitializeEnvironment();
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IIdentityIntrospectionClient>();
            services.AddSingleton<IIdentityIntrospectionClient, TestIdentityIntrospectionClient>();
        });
    }
}

/// <summary>
/// Validates one explicit test token and rejects every other token.
/// </summary>
public sealed class TestIdentityIntrospectionClient : IIdentityIntrospectionClient
{
    /// <inheritdoc />
    public Task<AuthenticatedUser?> ValidateSessionAsync(string token, CancellationToken cancellationToken = default)
    {
        AuthenticatedUser? user = token == "valid-test-session"
            ? new AuthenticatedUser(Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"), "Test User", "Engineer")
            : null;
        return Task.FromResult(user);
    }
}
