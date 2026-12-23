namespace Clinical.Audit.Contracts;

/// <summary>
/// One authorization denial. Carries no body, query string or clinical content (RNF-SEG-08).
/// <c>PatientId</c> is the opaque route id; <c>Resource</c> and <c>Action</c> (<c>read</c>, <c>write</c>, <c>addendum</c>) are
/// set for clinical routes only. <c>ClientIp</c> and <c>UserAgent</c> are personal data: audit retention, never application logs.
/// </summary>
public sealed record AccessDeniedEntry(
    Guid? TenantId,
    Guid? UserId,
    Guid? UnitId,
    string Permission,
    string Method,
    string Route,
    string? TraceId,
    Guid? PatientId = null,
    string? Resource = null,
    string? Action = null,
    string? ClientIp = null,
    string? UserAgent = null);
