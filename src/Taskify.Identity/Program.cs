using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Taskify.Identity.Configuration;
using Taskify.Identity.Endpoints;
using Taskify.Identity.Services;

if (args is ["--hash-password"])
{
    PasswordHashCommand.Run();
    return;
}

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);

var identityOptions = IdentityOptions.FromConfiguration(builder.Configuration);
builder.Services.AddSingleton(identityOptions);
builder.Services.AddSingleton<AccountStore>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddSingleton<SessionStore>();
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("login", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
    options.OnRejected = async (context, _) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            error = new
            {
                code = "rate_limited",
                message = "Too many sign-in attempts. Try again later."
            }
        });
    };
});
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 64 * 1024);

var app = builder.Build();
app.UseRateLimiter();
app.UseHttpsRedirection();
app.MapSessionEndpoints();
app.MapUserEndpoints();
app.MapDefaultEndpoints();
app.Run();

/// <summary>
/// Exposes the Identity entry assembly to integration-test hosting.
/// </summary>
namespace Taskify.Identity
{
    /// <summary>
    /// Exposes the Identity entry assembly to integration-test hosting.
    /// </summary>
    public sealed class IdentityAppMarker
    {
    }
}
