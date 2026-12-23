using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Patients.Contracts;
using Clinical.Scheduling.Contracts;
using Microsoft.AspNetCore.Http;

namespace Clinical.MedicalRecords;

/// <summary>Caller context once the scope check passed.</summary>
internal sealed record ClinicalScope(Guid TenantId, Guid UnitId, Guid UserId, string PatientName);

/// <summary>
/// RN-23 scope: the permission policy already proved the clinician role in the active unit. Here the patient must
/// exist in the tenant (else 404) and have a non-cancelled appointment in that unit (else audited 403).
/// </summary>
internal sealed class MedicalRecordAccess(
    ICurrentUser currentUser,
    IPatientDirectory patients,
    IAppointmentDirectory appointments,
    IClinicalAccessRecorder access)
{
    public const string RecordResource = "medical-record";

    public async Task<(ClinicalScope? Scope, IResult? Failure)> AuthorizeAsync(
        Guid patientId,
        CancellationToken cancellationToken)
    {
        if (currentUser is not { UserId: { } userId, TenantId: { } tenantId, UnitId: { } unitId })
        {
            return (null, Results.NotFound());
        }

        if ((await patients.FindAsync(tenantId, [patientId], cancellationToken)) is not [{ } patient])
        {
            return (null, Results.NotFound());
        }

        if (!await appointments.HasAppointmentInUnitsAsync(tenantId, patientId, [unitId], cancellationToken))
        {
            await DenyAsync(patientId, RecordResource, cancellationToken);
            return (null, Forbidden());
        }

        return (new ClinicalScope(tenantId, unitId, userId, patient.SocialName ?? patient.FullName), null);
    }

    /// <summary>
    /// Records the clinical-trail denial (opaque patient id). The generic trail row, with IP and user agent, is written once per
    /// 403 by <see cref="DeniedResponseAuditFilter"/> (scope) or the authorization handler (permission).
    /// </summary>
    public async Task DenyAsync(Guid patientId, string resource, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is { } tenantId)
        {
            await access.RecordAsync(new ClinicalAccessEntry(tenantId, currentUser.UserId, currentUser.UnitId, patientId, resource, "denied"), cancellationToken);
        }
    }

    public static IResult Forbidden() => Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
}
