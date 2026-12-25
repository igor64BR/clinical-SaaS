using System.Data.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Clinical.Audit.Contracts;

/// <summary>Keys an endpoint uses to hand the audited target and reason to the platform audit middleware.</summary>
public static class PlatformAuditItems
{
    public const string PathPrefix = "/api/platform";

    public const string TargetTenant = "platform.audit.target-tenant";

    public const string Reason = "platform.audit.reason";

    public static void SetTarget(this HttpContext http, Guid tenantId) => http.Items[TargetTenant] = tenantId;

    /// <summary>Set once the endpoint stored the audit row inside its own transaction; the middleware then skips it.</summary>
    public const string Recorded = "platform.audit.recorded";

    public static void SetReason(this HttpContext http, string? reason) => http.Items[Reason] = reason;

    public static bool IsAuditRecorded(this HttpContext http) => http.Items.ContainsKey(Recorded);

    /// <summary>
    /// Records the successful outcome of a platform write on the write's own transaction. Call right before commit:
    /// if the audit insert fails, the transaction rolls back and nothing is applied.
    /// </summary>
    public static async Task RecordWriteAsync(
        this HttpContext http,
        IPlatformAccessRecorder recorder,
        DbTransaction transaction,
        int statusCode,
        CancellationToken cancellationToken)
    {
        await recorder.RecordAsync(transaction, BuildEntry(http, statusCode), cancellationToken);
        http.Items[Recorded] = true;
    }

    /// <summary>Single source of the audited shape (route pattern, never the raw path with ids or query).</summary>
    public static PlatformAccessEntry BuildEntry(HttpContext context, int status)
    {
        var raw = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        var route = string.IsNullOrEmpty(raw) ? context.Request.Path.Value ?? "unknown" : raw.Length > 1 ? raw.TrimEnd('/') : raw;
        var sub = context.User.FindFirst("sub")?.Value;
        var result = status is >= 200 and < 300
            ? PlatformAccessResults.Success
            : status is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden ? PlatformAccessResults.Denied : PlatformAccessResults.Error;

        return new PlatformAccessEntry(
            Guid.TryParse(sub, out var actor) ? actor : null,
            $"{context.Request.Method} {route}",
            context.Items.TryGetValue(TargetTenant, out var target) && target is Guid tenant ? tenant : null,
            context.Items.TryGetValue(Reason, out var reason) ? reason as string : null,
            context.Request.Method,
            route,
            System.Diagnostics.Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier,
            result,
            status);
    }
}
