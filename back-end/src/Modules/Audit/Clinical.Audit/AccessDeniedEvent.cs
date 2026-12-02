namespace Clinical.Audit;

/// <summary>One 403. No body, query or personal data. <c>TenantId</c> is null when the caller had no tenant.</summary>
public sealed class AccessDeniedEvent
{
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; }

    public Guid? UserId { get; set; }

    public Guid? UnitId { get; set; }

    public string Permission { get; set; } = string.Empty;

    public string Method { get; set; } = string.Empty;

    public string Route { get; set; } = string.Empty;

    public string? TraceId { get; set; }

    public DateTimeOffset OccurredAt { get; set; }
}
