using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Clinical.Audit.Contracts;

/// <summary>Endpoint metadata: the route (group) serves clinical data of this resource, with the patient in the <c>patientId</c> route value.</summary>
public sealed record ClinicalResourceMetadata(string Resource);

/// <summary>Builds the denial row from the request in one place, so every 403 of a route carries the same context.</summary>
public static class AccessDeniedEntryFactory
{
    public const int MaxUserAgentLength = 256;

    public static AccessDeniedEntry From(HttpContext http, Guid? tenantId, Guid? userId, Guid? unitId, string permission)
    {
        var endpoint = http.GetEndpoint();
        var raw = (endpoint as RouteEndpoint)?.RoutePattern.RawText;
        var route = string.IsNullOrEmpty(raw) ? "unknown" : raw.Length > 1 ? raw.TrimEnd('/') : raw;
        var clinical = endpoint?.Metadata.GetMetadata<ClinicalResourceMetadata>();
        Guid? patientId = clinical is not null && Guid.TryParse(http.GetRouteValue("patientId")?.ToString(), out var parsed) ? parsed : null;
        var userAgent = http.Request.Headers.UserAgent.ToString();
        return new AccessDeniedEntry(
            tenantId,
            userId,
            unitId,
            permission,
            http.Request.Method,
            route,
            System.Diagnostics.Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
            patientId,
            clinical?.Resource,
            clinical is null ? null : ActionOf(http.Request.Method, route),
            http.Connection.RemoteIpAddress?.ToString(),
            userAgent.Length == 0 ? null : userAgent.Length > MaxUserAgentLength ? userAgent[..MaxUserAgentLength] : userAgent);
    }

    private static string ActionOf(string method, string route) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method)
            ? "read"
            : route.Contains("/addenda", StringComparison.Ordinal) ? "addendum" : "write";
}
