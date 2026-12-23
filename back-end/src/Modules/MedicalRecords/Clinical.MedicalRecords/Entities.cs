using Clinical.SharedKernel.Persistence;

namespace Clinical.MedicalRecords;

/// <summary>The single record of a patient inside an organization (RN-23). Created on the first clinical write.</summary>
public sealed class MedicalRecord : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid PatientId { get; set; }

    public Guid UnitId { get; set; }

    public Guid CreatedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>One version of the anamnesis. A new version never changes an older one.</summary>
public sealed class AnamnesisVersion : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid MedicalRecordId { get; set; }

    public int Version { get; set; }

    public string TemplateSpecialty { get; set; } = string.Empty;

    public string TemplateVersion { get; set; } = string.Empty;

    /// <summary>JSON object validated against the template.</summary>
    public string Answers { get; set; } = "{}";

    public string? AlertNote { get; set; }

    public Guid AuthorUserId { get; set; }

    public Guid UnitId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Clinical note. Never updated or deleted: the database role has no such privilege. A correction is an <see cref="Addendum"/>.</summary>
public sealed class Evolution : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid MedicalRecordId { get; set; }

    public string Text { get; set; } = string.Empty;

    public Guid? AppointmentId { get; set; }

    /// <summary>Optional JSON object validated by the specialty (<c>IEvolutionExtension</c>).</summary>
    public string? SpecialtyPayload { get; set; }

    public Guid AuthorUserId { get; set; }

    public Guid UnitId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Correction of an evolution by its author, with a reason (D-11, D-12).</summary>
public sealed class Addendum : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid EvolutionId { get; set; }

    public string Reason { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public Guid AuthorUserId { get; set; }

    public Guid UnitId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
