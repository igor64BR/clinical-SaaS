using System.Net;
using System.Threading.RateLimiting;
using Clinical.Api;
using Clinical.Api.OpenApi;
using Clinical.Audit;
using Clinical.Catalog.Services;
using Clinical.Dentistry;
using Clinical.Identity;
using Clinical.Identity.Endpoints;
using Clinical.Indicators;
using Clinical.MedicalRecords;
using Clinical.Notifications;
using Clinical.Organizations.Platform;
using Clinical.Organizations.Units;
using Clinical.Patients.Privacy;
using Clinical.Patients.Registry;
using Clinical.Payments;
using Clinical.Platform;
using Clinical.PublicSearch.Pages;
using Clinical.Scheduling;
using Clinical.SharedKernel.Observability;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.AddClinicalTelemetry();
builder.Services.AddOpenApi(options => options.AddBearerSecurity());
builder.Services.AddProblemDetails();
builder.Services.AddModules(builder.Configuration);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    // Only proxies listed per environment may set the client IP; otherwise X-Forwarded-For is ignored (spoofing).
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = builder.Configuration.GetValue("ForwardedHeaders:ForwardLimit", 1);
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Clear();
    foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
    {
        options.KnownProxies.Add(IPAddress.Parse(proxy));
    }

    foreach (var network in builder.Configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [])
    {
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
    }
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        var problem = new ProblemDetails { Status = StatusCodes.Status429TooManyRequests, Title = "Too many requests" };
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
    };
    options.AddPolicy(AuthEndpointNames.LoginLimit, http => PerIp(http, builder.Configuration, "RateLimiting:LoginPerMinute", 10));
    options.AddPolicy(AuthEndpointNames.RefreshLimit, http => PerIp(http, builder.Configuration, "RateLimiting:RefreshPerMinute", 30));
    // Recovery and invitation links: per IP, 15 minute window. Forgot also has a per-address limit inside the endpoint.
    options.AddPolicy(AuthEndpointNames.ForgotLimit, http => PerIp(http, builder.Configuration, "RateLimiting:ForgotPerWindow", 5, TimeSpan.FromMinutes(15)));
    options.AddPolicy(AuthEndpointNames.ResetLimit, http => PerIp(http, builder.Configuration, "RateLimiting:ResetPerWindow", 10, TimeSpan.FromMinutes(15)));
    options.AddPolicy(PublicPageEndpoints.RateLimitPolicy, http => PerIp(http, builder.Configuration, "RateLimiting:PublicPagePerMinute", 60));
    options.AddPolicy(AuthEndpointNames.InvitationAcceptLimit, http => PerIp(http, builder.Configuration, "RateLimiting:InvitationAcceptPerWindow", 20, TimeSpan.FromMinutes(15)));
});
builder.Services.AddOutputCache(options =>
    options.AddPolicy(PublicPageEndpoints.CachePolicy, policy =>
        policy.Expire(TimeSpan.FromSeconds(PublicPageEndpoints.CacheSeconds)).SetVaryByRouteValue("slug")));
builder.Services
    .AddHealthChecks()
    .AddNpgSql(
        sp => sp.GetRequiredService<IConfiguration>().GetConnectionString("Postgres") ?? string.Empty,
        name: "postgres",
        tags: ["ready"]);

var app = builder.Build();

app.UseForwardedHeaders();
app.UseCorrelationId();
app.UseRateLimiter();
app.UseAuthentication();
app.UseTenantContext();
// Audit wraps the suspended guard so the 401 of a suspended organization on /api/platform is recorded too.
app.UsePlatformAccessAudit();
app.UseSuspendedOrganizationGuard();
app.UseAuthorization();
app.UseOutputCache();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

app.MapIdentityEndpoints();
app.MapUnitEndpoints();
app.MapPatientEndpoints();
app.MapPrivacyEndpoints();
app.MapCatalogEndpoints();
app.MapSchedulingEndpoints();
app.MapPaymentEndpoints();
app.MapIndicatorsEndpoints();
app.MapNotificationEndpoints();
app.MapNotificationsHub();
app.MapMedicalRecordEndpoints();
app.MapDentistryEndpoints();
app.MapPlatformEndpoints();
app.MapPlatformOrganizationWriteEndpoints();
app.MapPublicPageEndpoints();

await app.RunAsync();

static RateLimitPartition<string> PerIp(HttpContext http, IConfiguration configuration, string key, int fallback, TimeSpan? window = null) =>
    RateLimitPartition.GetFixedWindowLimiter(
        $"{key}:{http.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = configuration.GetValue(key, fallback),
            Window = window ?? TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        });

public partial class Program;
