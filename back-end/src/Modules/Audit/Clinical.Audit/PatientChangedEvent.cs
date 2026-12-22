using Clinical.SharedKernel.Persistence;

namespace Clinical.Audit;

/// <summary>One write on the patient registry. Patient by opaque id, fields by name, no values.</summary>
public sealed class PatientChangedEvent : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid? UserId { get; set; }

    public Guid? UnitId { get; set; }

    public Guid PatientId { get; set; }

    public string Action { get; set; } = string.Empty;

    /// <summary>Comma separated field names. Empty when the action has no fields.</summary>
    public string ChangedFields { get; set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; set; }
}
