namespace Clinical.Patients.Contracts;

/// <summary>Registry data other modules may show next to an appointment. No document, no clinical data.</summary>
public sealed record PatientContact(Guid Id, string FullName, string? SocialName, string? Mobile, string? Email = null, Guid? UserId = null);

/// <summary>Read access to the patient registry for other modules (no table access across modules).</summary>
public interface IPatientDirectory
{
    /// <summary>Patients of one tenant by id. Unknown ids and ids of other tenants are simply absent.</summary>
    Task<IReadOnlyList<PatientContact>> FindAsync(Guid tenantId, IReadOnlyCollection<Guid> patientIds, CancellationToken cancellationToken);

    /// <summary>The patient of the tenant linked to the account, or null when there is none (or it was anonymized).</summary>
    Task<PatientContact?> FindByUserAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken);
}
