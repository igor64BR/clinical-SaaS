using Clinical.Audit.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Clinical.Audit;

/// <summary>
/// Records every authenticated call to <c>/api/platform/*</c>, including the ones authorization refuses (403).
/// Runs around the authorization middleware so the outcome is known. The endpoint hands over target and reason.
/// </summary>
internal sealed class PlatformAccessMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IPlatformAccessRecorder recorder)
    {
        if (!context.Request.Path.StartsWithSegments(PlatformAuditItems.PathPrefix) || context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        try
        {
            await next(context);
        }
        catch
        {
            await RecordAsync(context, recorder, StatusCodes.Status500InternalServerError);
            throw;
        }

        await RecordAsync(context, recorder, context.Response.StatusCode);
    }

    private static async Task RecordAsync(HttpContext context, IPlatformAccessRecorder recorder, int status)
    {
        var raw = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        var route = string.IsNullOrEmpty(raw) ? context.Request.Path.Value ?? "unknown" : raw.Length > 1 ? raw.TrimEnd('/') : raw;
        var sub = context.User.FindFirst("sub")?.Value;
        var result = status is >= 200 and < 300
            ? PlatformAccessResults.Success
            : status is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden ? PlatformAccessResults.Denied : PlatformAccessResults.Error;

        await recorder.RecordAsync(
            new PlatformAccessEntry(
                Guid.TryParse(sub, out var actor) ? actor : null,
                $"{context.Request.Method} {route}",
                context.Items.TryGetValue(PlatformAuditItems.TargetTenant, out var target) && target is Guid tenant ? tenant : null,
                context.Items.TryGetValue(PlatformAuditItems.Reason, out var reason) ? reason as string : null,
                context.Request.Method,
                route,
                System.Diagnostics.Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier,
                result,
                status),
            CancellationToken.None);
    }
}

public static class PlatformAccessApplicationBuilderExtensions
{
    /// <summary>Place after authentication and before authorization.</summary>
    public static IApplicationBuilder UsePlatformAccessAudit(this IApplicationBuilder app) => app.UseMiddleware<PlatformAccessMiddleware>();
}
