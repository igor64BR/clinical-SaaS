using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Clinical.MedicalRecords.Contracts;

/// <summary>
/// Single place that audits a 403 produced inside a clinical endpoint (scope RN-23, addendum or void by a non-author).
/// A 403 of the permission policy never reaches endpoints: the authorization handler audits that one.
/// </summary>
public sealed class DeniedResponseAuditFilter(ICurrentUser user, IAccessDeniedRecorder recorder) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var result = await next(context);
        if (result is IStatusCodeHttpResult { StatusCode: StatusCodes.Status403Forbidden })
        {
            var http = context.HttpContext;
            var permission = http.GetEndpoint()?.Metadata.GetOrderedMetadata<IAuthorizeData>()
                .Select(data => data.Policy)
                .FirstOrDefault(policy => policy?.StartsWith(PermissionEndpointExtensions.PolicyPrefix, StringComparison.Ordinal) == true)?[PermissionEndpointExtensions.PolicyPrefix.Length..] ?? "unknown";
            // RN-22 hands its reason over (professional_registry_inactive) so the trail says why, in one row.
            if (http.Items.TryGetValue(ProfessionalRegistryErrors.DenialReasonItem, out var reason) && reason is string text)
            {
                permission = text;
            }

            await recorder.RecordAsync(
                AccessDeniedEntryFactory.From(http, user.TenantId, user.UserId, user.UnitId, permission),
                http.RequestAborted);
        }

        return result;
    }
}
