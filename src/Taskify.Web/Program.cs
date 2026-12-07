using Taskify.Web.Components;
using Taskify.Web.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddSingleton<BffSessionStore>();
builder.Services.AddScoped<AuthenticationService>();
builder.Services.AddScoped<TaskifyApiClient>();
builder.Services.AddHttpClient("identity", client =>
    client.BaseAddress = GetServiceAddress(builder.Configuration["IdentityService:BaseAddress"], "identity"));
builder.Services.AddHttpClient("work", client =>
    client.BaseAddress = GetServiceAddress(builder.Configuration["WorkService:BaseAddress"], "work"));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "__Host-Taskify";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.Path = "/";
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-Taskify-Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/auth/login", SignInAsync).AllowAnonymous();
app.MapPost("/auth/logout", SignOutAsync).RequireAuthorization();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapDefaultEndpoints();

app.Run();

static Uri GetServiceAddress(string? configuredAddress, string serviceName)
{
    var address = configuredAddress ?? $"https://{serviceName}";
    return new Uri(address, UriKind.Absolute);
}

/// <summary>
/// Validates the antiforgery token and exchanges credentials for a protected browser session.
/// </summary>
static async Task<IResult> SignInAsync(
    HttpContext context,
    IAntiforgery antiforgery,
    AuthenticationService authentication,
    CancellationToken cancellationToken)
{
    if (context.Request.ContentLength is > 4096)
    {
        return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
    }

    try
    {
        await antiforgery.ValidateRequestAsync(context);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest();
    }

    var form = await context.Request.ReadFormAsync(cancellationToken);
    var userName = form["userName"].ToString();
    var password = form["password"].ToString();
    try
    {
        return await authentication.SignInAsync(context, userName, password, cancellationToken)
            ? Results.Redirect("/projects")
            : Results.Redirect("/login?error=1");
    }
    catch (HttpRequestException)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch (InvalidOperationException)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
}

/// <summary>
/// Validates the antiforgery token, revokes the upstream session, and clears the browser cookie.
/// </summary>
static async Task<IResult> SignOutAsync(
    HttpContext context,
    IAntiforgery antiforgery,
    AuthenticationService authentication,
    CancellationToken cancellationToken)
{
    try
    {
        await antiforgery.ValidateRequestAsync(context);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest();
    }

    try
    {
        await authentication.SignOutAsync(context, cancellationToken);
        return Results.Redirect("/login?signedOut=1");
    }
    catch (HttpRequestException)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch (InvalidOperationException)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
}

/// <summary>
/// Exposes the web entry assembly to hosting and integration tools.
/// </summary>
public partial class Program
{
}
