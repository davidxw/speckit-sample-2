using Taskify.Identity.Domain;

namespace Taskify.Identity.Configuration;

/// <summary>
/// Holds validated volatile Identity service configuration.
/// </summary>
public sealed class IdentityOptions
{
    private IdentityOptions(IReadOnlyList<UserAccount> users, string serviceCredential, TimeSpan sessionLifetime)
    {
        Users = users;
        ServiceCredential = serviceCredential;
        SessionLifetime = sessionLifetime;
    }

    /// <summary>
    /// Gets the exact configured five-user set.
    /// </summary>
    public IReadOnlyList<UserAccount> Users { get; }

    /// <summary>
    /// Gets the dedicated service credential for introspection.
    /// </summary>
    public string ServiceCredential { get; }

    /// <summary>
    /// Gets the configured lifetime for opaque sessions.
    /// </summary>
    public TimeSpan SessionLifetime { get; }

    /// <summary>
    /// Parses Identity configuration and validates required accounts and secrets at startup.
    /// </summary>
    /// <param name="configuration">Application configuration provider.</param>
    /// <returns>Validated Identity options.</returns>
    /// <exception cref="InvalidOperationException">Configuration is missing or invalid.</exception>
    public static IdentityOptions FromConfiguration(IConfiguration configuration)
    {
        var users = configuration.GetSection("Identity:Users").GetChildren()
            .Select(section => new UserAccount(
                ParseId(section["Id"], section.Path),
                RequiredText(section["UserName"], $"{section.Path}:UserName", 100),
                RequiredText(section["DisplayName"], $"{section.Path}:DisplayName", 100),
                RequiredText(section["Role"], $"{section.Path}:Role", 32),
                RequiredText(section["PasswordHash"], $"{section.Path}:PasswordHash", 2048)))
            .ToArray();

        if (users.Length != 5)
        {
            throw new InvalidOperationException("Identity:Users must contain exactly five configured accounts.");
        }

        if (users.Select(user => user.Id).Distinct().Count() != 5
            || users.Select(user => user.UserName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 5
            || users.Select(user => user.DisplayName).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 5)
        {
            throw new InvalidOperationException("Configured account IDs, usernames, and display names must be distinct.");
        }

        if (users.Count(user => user.Role == "ProductManager") != 1
            || users.Count(user => user.Role == "Engineer") != 4
            || users.Any(user => user.Role is not ("ProductManager" or "Engineer")))
        {
            throw new InvalidOperationException("Identity:Users must contain one ProductManager and four Engineers.");
        }

        var serviceCredential = RequiredText(
            configuration["Identity:ServiceCredential"],
            "Identity:ServiceCredential",
            512);
        if (serviceCredential.Length < 32)
        {
            throw new InvalidOperationException("Identity:ServiceCredential must contain at least 32 characters.");
        }

        if (!int.TryParse(configuration["Identity:SessionLifetimeMinutes"], out var lifetimeMinutes)
            || lifetimeMinutes is < 1 or > 1440)
        {
            throw new InvalidOperationException("Identity:SessionLifetimeMinutes must be between 1 and 1440.");
        }

        if (users.Any(user => !IsSupportedPasswordHash(user.PasswordHash)))
        {
            throw new InvalidOperationException("Each configured PasswordHash must be a valid ASP.NET Core Identity v3 hash.");
        }

        return new IdentityOptions(users, serviceCredential, TimeSpan.FromMinutes(lifetimeMinutes));
    }

    /// <summary>
    /// Parses a nonempty configured account identifier.
    /// </summary>
    private static Guid ParseId(string? value, string path)
    {
        if (!Guid.TryParse(value, out var id) || id == Guid.Empty)
        {
            throw new InvalidOperationException($"{path}:Id must be a non-empty UUID.");
        }

        return id;
    }

    /// <summary>
    /// Reads a required configuration value within its permitted maximum length.
    /// </summary>
    private static string RequiredText(string? value, string path, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maximumLength)
        {
            throw new InvalidOperationException($"{path} must be present and within its length limit.");
        }

        return value;
    }

    /// <summary>
    /// Validates the version and shape of a standard ASP.NET Core Identity v3 salted hash.
    /// </summary>
    private static bool IsSupportedPasswordHash(string passwordHash)
    {
        try
        {
            var decoded = Convert.FromBase64String(passwordHash);
            return decoded.Length >= 50 && decoded[0] == 0x01;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
