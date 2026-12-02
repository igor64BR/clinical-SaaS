using Clinical.Audit.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Clinical.Identity.Authorization;

/// <summary>Writes every 403 of an authenticated user to the audit trail, then lets the default handler answer.</summary>
internal sealed class AccessDeniedResultHandler(IAccessDeniedRecorder recorder) : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden && context.User.Identity?.IsAuthenticated == true)
        {
            var permission = authorizeResult.AuthorizationFailure?.FailedRequirements
                .OfType<PermissionRequirement>()
                .FirstOrDefault()?.Permission ?? "unknown";
            await recorder.RecordAsync(context.ToDeniedEntry(permission), context.RequestAborted);
        }

        await _default.HandleAsync(next, context, policy, authorizeResult);
    }
}

internal static class AccessDeniedEntryFactory
{
    public static AccessDeniedEntry ToDeniedEntry(this HttpContext context, string permission) =>
        new(
            context.User.TenantId(),
            context.User.UserId(),
            context.User.UnitId(),
            permission,
            context.Request.Method,
            RouteOf(context),
            System.Diagnostics.Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);

    private static string RouteOf(HttpContext context)
    {
        var raw = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        return string.IsNullOrEmpty(raw) ? "unknown" : raw.Length > 1 ? raw.TrimEnd('/') : raw;
    }
}
