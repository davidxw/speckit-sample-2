var builder = DistributedApplication.CreateBuilder(args);

var serviceCredential = RequiredConfiguration("TASKIFY_IDENTITY_SERVICE_CREDENTIAL");
var identity = builder.AddProject<Projects.Taskify_Identity>("identity")
    .WithEnvironment("Identity__ServiceCredential", serviceCredential)
    .WithEnvironment("Identity__SessionLifetimeMinutes", "30")
    .WithHttpHealthCheck("/health");

for (var index = 0; index < 5; index++)
{
    var userIndex = index + 1;
    var settingsIndex = index;
    identity
        .WithEnvironment($"Identity__Users__{settingsIndex}__Id", RequiredConfiguration($"TASKIFY_USER_{userIndex}_ID"))
        .WithEnvironment($"Identity__Users__{settingsIndex}__UserName", RequiredConfiguration($"TASKIFY_USER_{userIndex}_USERNAME"))
        .WithEnvironment($"Identity__Users__{settingsIndex}__DisplayName", RequiredConfiguration($"TASKIFY_USER_{userIndex}_DISPLAY_NAME"))
        .WithEnvironment($"Identity__Users__{settingsIndex}__Role", RequiredConfiguration($"TASKIFY_USER_{userIndex}_ROLE"))
        .WithEnvironment($"Identity__Users__{settingsIndex}__PasswordHash", RequiredConfiguration($"TASKIFY_USER_{userIndex}_PASSWORD_HASH"));
}

var work = builder.AddProject<Projects.Taskify_Work>("work")
    .WithReference(identity)
    .WaitFor(identity)
    .WithEnvironment("IdentityService__Credential", serviceCredential)
    .WithHttpHealthCheck("/health");

var notifications = builder.AddProject<Projects.Taskify_Notifications>("notifications")
    .WithReference(identity)
    .WaitFor(identity)
    .WithEnvironment("IdentityService__Credential", serviceCredential)
    .WithHttpHealthCheck("/health");

builder.AddProject<Projects.Taskify_Web>("web")
    .WithReference(identity)
    .WithReference(work)
    .WaitFor(identity)
    .WaitFor(work)
    .WithHttpHealthCheck("/health");

builder.Build().Run();

/// <summary>
/// Reads required runtime-injected configuration without placing secret values in source or logs.
/// </summary>
static string RequiredConfiguration(string key) =>
    !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key))
        ? Environment.GetEnvironmentVariable(key)!
        : throw new InvalidOperationException($"{key} must be provided through the runtime secret/configuration provider.");
