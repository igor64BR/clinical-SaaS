namespace Clinical.Audit;

/// <summary>One call to <c>/api/platform/*</c>. Global table: no tenant RLS, written by the app role, read by the platform role only.</summary>
public sealed class PlatformAccessEvent
{
    public Guid Id { get; set; }

    public Guid? ActorUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public Guid? TargetTenantId { get; set; }

    public string? Reason { get; set; }

    public string Method { get; set; } = string.Empty;

    public string Route { get; set; } = string.Empty;

    public string? TraceId { get; set; }

    public string Result { get; set; } = string.Empty;

    public int StatusCode { get; set; }

    public DateTimeOffset OccurredAt { get; set; }
}
