using System.Text.Json.Serialization;
using Taskify.ServiceDefaults.Authentication;
using Taskify.Notifications.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services.AddIdentityIntrospectionClient(builder.Configuration);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 64 * 1024);

var app = builder.Build();
app.UseHttpsRedirection();
app.MapNotificationEndpoints();
app.MapDefaultEndpoints();
app.Run();

/// <summary>
/// Exposes the Notifications entry assembly to integration-test hosting.
/// </summary>
namespace Taskify.Notifications
{
    /// <summary>
    /// Exposes the Notifications entry assembly to integration-test hosting.
    /// </summary>
    public sealed class NotificationsAppMarker
    {
    }
}
