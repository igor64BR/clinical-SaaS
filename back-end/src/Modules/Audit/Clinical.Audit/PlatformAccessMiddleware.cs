using Clinical.Audit.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace Clinical.Audit;

/// <summary>
/// Records every authenticated call to <c>/api/platform/*</c>, including the ones authorization refuses (403).
/// Runs around the authorization middleware so the outcome is known. The endpoint hands over target and reason.
/// Fail-closed (LGPD): the response is held in memory until the audit row is stored. If the write fails, the caller
/// gets a 500 and none of the held data leaves the server.
/// </summary>
internal sealed partial class PlatformAccessMiddleware(RequestDelegate next, ILogger<PlatformAccessMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IPlatformAccessRecorder recorder)
    {
        if (!context.Request.Path.StartsWithSegments(PlatformAuditItems.PathPrefix) || context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var original = context.Features.Get<IHttpResponseBodyFeature>()!;
        var buffer = new MemoryStream();
        context.Features.Set<IHttpResponseBodyFeature>(new StreamResponseBodyFeature(buffer));
        try
        {
            try
            {
                await next(context);
            }
            catch
            {
                await TryRecordAsync(context, recorder, StatusCodes.Status500InternalServerError);
                throw;
            }

            if (!await TryRecordAsync(context, recorder, context.Response.StatusCode))
            {
                context.Features.Set(original);
                // Drop only endpoint payload headers; keep pipeline headers (CORS, security).
                context.Response.Headers.ContentLength = null;
                context.Response.Headers.ContentType = default;
                context.Response.Headers.Location = default;
                context.Response.Headers.ETag = default;
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(
                    new ProblemDetails { Status = StatusCodes.Status500InternalServerError, Title = "Request could not be audited" },
                    context.RequestAborted);
                return;
            }

            context.Features.Set(original);
            buffer.Position = 0;
            await buffer.CopyToAsync(context.Response.Body, context.RequestAborted);
        }
        finally
        {
            context.Features.Set(original);
        }
    }

    private async Task<bool> TryRecordAsync(HttpContext context, IPlatformAccessRecorder recorder, int status)
    {
        try
        {
            await RecordAsync(context, recorder, status);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogAuditFailed(exception);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Platform access audit could not be stored; request failed closed")]
    private partial void LogAuditFailed(Exception exception);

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
