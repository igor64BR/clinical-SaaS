using Microsoft.AspNetCore.Http;

namespace Clinical.MedicalRecords.Contracts;

/// <summary>Caller context once the scope check passed.</summary>
public sealed record ClinicalScope(Guid TenantId, Guid UnitId, Guid UserId, string PatientName);

/// <summary>
/// RN-23 scope shared by every clinical route (medical record and specialties): the permission policy already proved the
/// clinician role in the active unit; here the patient must exist in the tenant (else 404) and have a non-cancelled appointment
/// in that unit (else audited 403 on the clinical trail with the given resource).
/// </summary>
public interface IClinicalScopeGuard
{
    Task<(ClinicalScope? Scope, IResult? Failure)> AuthorizeAsync(Guid patientId, string resource, CancellationToken cancellationToken);

    /// <summary>Records the clinical-trail denial (opaque patient id) for a 403 decided by the caller, for example a non-author.</summary>
    Task DenyAsync(Guid patientId, string resource, CancellationToken cancellationToken);
}
