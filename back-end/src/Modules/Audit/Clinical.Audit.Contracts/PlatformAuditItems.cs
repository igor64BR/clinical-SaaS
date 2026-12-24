using Microsoft.AspNetCore.Http;

namespace Clinical.Audit.Contracts;

/// <summary>Keys an endpoint uses to hand the audited target and reason to the platform audit middleware.</summary>
public static class PlatformAuditItems
{
    public const string PathPrefix = "/api/platform";

    public const string TargetTenant = "platform.audit.target-tenant";

    public const string Reason = "platform.audit.reason";

    public static void SetTarget(this HttpContext http, Guid tenantId) => http.Items[TargetTenant] = tenantId;

    public static void SetReason(this HttpContext http, string? reason) => http.Items[Reason] = reason;
}
