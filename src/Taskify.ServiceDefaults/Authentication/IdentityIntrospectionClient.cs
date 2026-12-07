using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Taskify.ServiceDefaults.Authentication;

/// <summary>
/// Calls the protected Identity introspection endpoint using the dedicated service credential.
/// </summary>
public sealed class IdentityIntrospectionClient : IIdentityIntrospectionClient
{
    private readonly HttpClient _httpClient;
    private readonly IdentityServiceOptions _options;

    /// <summary>
    /// Creates an introspection client with its configured service credential.
    /// </summary>
    /// <param name="httpClient">Discovery-aware HTTP client.</param>
    /// <param name="options">Validated Identity service options.</param>
    public IdentityIntrospectionClient(HttpClient httpClient, IdentityServiceOptions options)
    {
        _httpClient = httpClient;
        _options = options;
    }

    /// <inheritdoc />
    public async Task<AuthenticatedUser?> ValidateSessionAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 512)
        {
            return null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/internal/session-introspection")
        {
            Content = JsonContent.Create(new IntrospectionRequest(token))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ServiceCredential);

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new IdentityServiceUnavailableException("Identity session validation is unavailable.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new IdentityServiceUnavailableException("Identity session validation timed out.", exception);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable
                || response.StatusCode == HttpStatusCode.BadGateway
                || response.StatusCode == HttpStatusCode.GatewayTimeout)
            {
                throw new IdentityServiceUnavailableException("Identity session validation is unavailable.");
            }

            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new IdentityServiceUnavailableException("Identity returned an unexpected session-validation response.");
            }

            IntrospectionResponse? result;
            try
            {
                result = await response.Content.ReadFromJsonAsync<IntrospectionResponse>(cancellationToken);
            }
            catch (JsonException exception)
            {
                throw new IdentityServiceUnavailableException("Identity returned an invalid session-validation response.", exception);
            }

            if (result is null)
            {
                throw new IdentityServiceUnavailableException("Identity returned an empty session-validation response.");
            }

            return result.Active && result.User is not null
                ? new AuthenticatedUser(result.User.Id, result.User.DisplayName, result.User.Role)
                : null;
        }
    }

    private sealed record IntrospectionRequest(string Token);

    private sealed record IntrospectionResponse(bool Active, PublicUser? User);

    private sealed record PublicUser(Guid Id, string DisplayName, string Role);
}

/// <summary>
/// Registers the common, fail-closed Identity introspection client.
/// </summary>
public static class IdentityIntrospectionServiceCollectionExtensions
{
    /// <summary>
    /// Adds an introspection client with validated secret-backed configuration.
    /// </summary>
    /// <param name="services">Application service collection.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddIdentityIntrospectionClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = IdentityServiceOptions.FromConfiguration(configuration);
        services.AddSingleton(options);
        services.AddHttpClient<IIdentityIntrospectionClient, IdentityIntrospectionClient>(
            client => client.BaseAddress = options.BaseAddress);
        return services;
    }
}
