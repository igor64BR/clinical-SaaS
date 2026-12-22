using Clinical.SharedKernel.Persistence;

namespace Clinical.Patients;

/// <summary>Legal guardian link between two patients of the same organization (RN-37, D-45).</summary>
public sealed class Guardianship : ITenantOwned
{
    public const string PendingDocument = "pending_document";
    public const string Verified = "verified";
    public const string Ended = "ended";

    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid PatientId { get; set; }

    public Guid GuardianPatientId { get; set; }

    public string Status { get; set; } = PendingDocument;

    public Guid? VerifiedBy { get; set; }

    public DateTimeOffset? VerifiedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
