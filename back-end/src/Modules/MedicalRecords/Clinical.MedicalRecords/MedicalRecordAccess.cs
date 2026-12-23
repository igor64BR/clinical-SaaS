using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Patients.Contracts;
using Clinical.Scheduling.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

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
    IAccessDeniedRecorder denials,
    IClinicalAccessRecorder access)
{
    public const string RecordResource = "medical-record";

    public async Task<(ClinicalScope? Scope, IResult? Failure)> AuthorizeAsync(
        HttpContext http,
        Guid patientId,
        string permission,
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
            await DenyAsync(http, permission, patientId, RecordResource, cancellationToken);
            return (null, Forbidden());
        }

        return (new ClinicalScope(tenantId, unitId, userId, patient.SocialName ?? patient.FullName), null);
    }

    /// <summary>Records the denial in both trails: the generic one (no patient) and the clinical one (opaque patient id).</summary>
    public async Task DenyAsync(HttpContext http, string permission, Guid patientId, string resource, CancellationToken cancellationToken)
    {
        var route = (http.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unknown";
        await denials.RecordAsync(
            new AccessDeniedEntry(currentUser.TenantId, currentUser.UserId, currentUser.UnitId, permission, http.Request.Method, route, System.Diagnostics.Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier),
            cancellationToken);
        if (currentUser.TenantId is { } tenantId)
        {
            await access.RecordAsync(new ClinicalAccessEntry(tenantId, currentUser.UserId, currentUser.UnitId, patientId, resource, "denied"), cancellationToken);
        }
    }

    public static IResult Forbidden() => Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
}
