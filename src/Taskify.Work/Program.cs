using System.Text.Json.Serialization;
using Taskify.ServiceDefaults.Authentication;
using Taskify.Work.Endpoints;
using Taskify.Work.Services;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services.AddIdentityIntrospectionClient(builder.Configuration);
builder.Services.AddSingleton<ProjectStore>();
builder.Services.AddSingleton<ProjectService>();
builder.Services.AddSingleton<TaskStore>();
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 64 * 1024);

var app = builder.Build();
app.UseHttpsRedirection();
app.MapProjectEndpoints();
app.MapTaskEndpoints();
app.MapDefaultEndpoints();
app.Run();

/// <summary>
/// Exposes the Work entry assembly to integration-test hosting.
/// </summary>
namespace Taskify.Work
{
    /// <summary>
    /// Exposes the Work entry assembly to integration-test hosting.
    /// </summary>
    public sealed class WorkAppMarker
    {
    }
}
