using Clinical.Audit.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;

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

internal static class AccessDeniedEntryExtensions
{
    public static AccessDeniedEntry ToDeniedEntry(this HttpContext context, string permission) =>
        AccessDeniedEntryFactory.From(context, context.User.TenantId(), context.User.UserId(), context.User.UnitId(), permission);
}
