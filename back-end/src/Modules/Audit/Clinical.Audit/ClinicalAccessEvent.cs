using Clinical.SharedKernel.Persistence;

namespace Clinical.Audit;

/// <summary>One access to clinical data. Append-only: <c>clinical_app</c> holds SELECT and INSERT only. Retention 20 years (RF-AUD-05, documented only).</summary>
public sealed class ClinicalAccessEvent : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid? UserId { get; set; }

    public Guid? UnitId { get; set; }

    public Guid? PatientId { get; set; }

    public string Resource { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; set; }
}
