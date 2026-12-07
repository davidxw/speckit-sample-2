using Microsoft.Extensions.Configuration;

namespace Taskify.ServiceDefaults.Authentication;

/// <summary>
/// Holds the server-to-server configuration required to introspect user sessions.
/// </summary>
public sealed class IdentityServiceOptions
{
    /// <summary>
    /// Initializes a validated Identity service configuration.
    /// </summary>
    /// <param name="serviceCredential">The secret used only by trusted services.</param>
    /// <param name="baseAddress">The Identity service base address.</param>
    public IdentityServiceOptions(string serviceCredential, Uri baseAddress)
    {
        ServiceCredential = serviceCredential;
        BaseAddress = baseAddress;
    }

    /// <summary>
    /// Gets the service credential; it must never be logged or returned to a caller.
    /// </summary>
    public string ServiceCredential { get; }

    /// <summary>
    /// Gets the Identity API base address.
    /// </summary>
    public Uri BaseAddress { get; }

    /// <summary>
    /// Reads required configuration and fails closed if it is missing or malformed.
    /// </summary>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>Validated Identity service options.</returns>
    /// <exception cref="InvalidOperationException">Required configuration is invalid.</exception>
    public static IdentityServiceOptions FromConfiguration(IConfiguration configuration)
    {
        var credential = configuration["IdentityService:Credential"];
        if (string.IsNullOrWhiteSpace(credential) || credential.Length < 32)
        {
            throw new InvalidOperationException("IdentityService:Credential must contain at least 32 characters.");
        }

        var address = configuration["IdentityService:BaseAddress"] ?? "https+http://identity";
        if (!Uri.TryCreate(address, UriKind.Absolute, out var baseAddress)
            || (baseAddress.Scheme != Uri.UriSchemeHttp
                && baseAddress.Scheme != Uri.UriSchemeHttps
                && baseAddress.Scheme != "https+http"))
        {
            throw new InvalidOperationException("IdentityService:BaseAddress must be an absolute HTTP service address.");
        }

        return new IdentityServiceOptions(credential, baseAddress);
    }
}
