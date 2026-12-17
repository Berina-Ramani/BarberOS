using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Claims;
using System.Net;
using System.Threading.RateLimiting;
using BarberOS.Api.Data;
using BarberOS.Api.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AdminAuditSaveChangesInterceptor>();
builder.Services.AddDbContext<BarberDbContext>((services, options) =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("BarberOS"))
        .AddInterceptors(services.GetRequiredService<AdminAuditSaveChangesInterceptor>()));
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
                               Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
    {
        if (!IPAddress.TryParse(proxy, out var address))
            throw new InvalidOperationException($"ForwardedHeaders:KnownProxies contains an invalid IP address: {proxy}");
        options.KnownProxies.Add(address);
    }
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 10,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            }));
    options.AddPolicy("public-booking", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 30,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            }));
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "BarberOS.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
        options.Events.OnValidatePrincipal = async context =>
        {
            var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var userEmail = context.Principal?.FindFirstValue(ClaimTypes.Email);
            var database = context.HttpContext.RequestServices.GetRequiredService<BarberDbContext>();
            var user = Guid.TryParse(userId, out var id)
                ? await database.Users.Where(candidate => candidate.Id == id)
                    .Select(candidate => new { candidate.IsActive, candidate.PasswordHash })
                    .SingleOrDefaultAsync()
                : null;
            var isActiveUser = user is not null && user.IsActive &&
                string.Equals(
                    context.Principal?.FindFirstValue("password_version"),
                    PasswordSessionVersion.For(user.PasswordHash),
                    StringComparison.Ordinal);
            var adminEmail = builder.Configuration["PlatformAdmin:Email"];
            var isPlatformAdmin = !string.IsNullOrWhiteSpace(adminEmail) &&
                string.Equals(userEmail, adminEmail, StringComparison.OrdinalIgnoreCase);
            var hasActiveOrganization = isPlatformAdmin ||
                Guid.TryParse(context.Principal?.FindFirstValue("tenant_id"), out var organizationId) &&
                await database.Organizations.AnyAsync(organization =>
                    organization.Id == organizationId && organization.IsActive &&
                    (organization.AccessUntilUtc == null || organization.AccessUntilUtc > DateTime.UtcNow));
            if (!isActiveUser || !hasActiveOrganization)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();
var requestDurations = new ConcurrentQueue<double>();
var applicationStartedAtUtc = DateTime.UtcNow;
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>()?.Error;
    if (exception is not null)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(exception, "Unhandled request exception for {Method} {Path}", context.Request.Method, context.Request.Path);
    }
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { message = "Ndodhi një gabim i papritur. Provoni përsëri më vonë." });
}));

app.UseForwardedHeaders();
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<BarberDbContext>();
    await database.Database.MigrateAsync();
}

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["Server-Timing"] = $"app;dur={stopwatch.Elapsed.TotalMilliseconds:F1}";
        return Task.CompletedTask;
    });
    try
    {
        await next();
    }
    finally
    {
        stopwatch.Stop();
        requestDurations.Enqueue(stopwatch.Elapsed.TotalMilliseconds);
        while (requestDurations.Count > 1000)
            requestDurations.TryDequeue(out _);
    }
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (BarberDbContext database) =>
{
    var databaseAvailable = await database.Database.CanConnectAsync();
    var recentDurations = requestDurations.ToArray();
    var averageResponseTimeMs = recentDurations.Length == 0 ? 0 : recentDurations.Average();
    var status = databaseAvailable ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable;
    return Results.Json(new
    {
        status = databaseAvailable ? "ok" : "degraded",
        database = databaseAvailable ? "ok" : "unavailable",
        uptimeSeconds = Math.Round((DateTime.UtcNow - applicationStartedAtUtc).TotalSeconds, 1),
        averageResponseTimeMs = Math.Round(averageResponseTimeMs, 1),
        measuredRequests = recentDurations.Length
    }, statusCode: status);
});
app.MapFallbackToFile("index.html");
app.Run();

public partial class Program { }
