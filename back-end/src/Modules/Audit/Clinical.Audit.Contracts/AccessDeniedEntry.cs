namespace Clinical.Audit.Contracts;

/// <summary>One authorization denial. Carries no body, query string or personal data (RNF-SEG-08).</summary>
public sealed record AccessDeniedEntry(
    Guid? TenantId,
    Guid? UserId,
    Guid? UnitId,
    string Permission,
    string Method,
    string Route,
    string? TraceId);
