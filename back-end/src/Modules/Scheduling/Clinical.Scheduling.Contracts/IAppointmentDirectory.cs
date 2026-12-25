namespace Clinical.Scheduling.Contracts;

/// <summary>Appointment facts other modules may use (ids, service name snapshot, status, start). No clinical data.</summary>
public sealed record AppointmentSummary(
    Guid Id,
    Guid UnitId,
    Guid PatientId,
    Guid ServiceId,
    string ServiceName,
    string Status,
    bool IsCancelledOrExpired,
    DateTimeOffset StartsAt);

/// <summary>Read access to appointments for other modules (no table access across modules). Answers carry no appointment data.</summary>
public interface IAppointmentDirectory
{
    /// <summary>True when the patient has or had a non-cancelled appointment in any of the units, inside the tenant.</summary>
    Task<bool> HasAppointmentInUnitsAsync(
        Guid tenantId,
        Guid patientId,
        IReadOnlyCollection<Guid> unitIds,
        CancellationToken cancellationToken);

    /// <summary>True when the appointment exists in the tenant, belongs to the patient and the unit, and is not cancelled.</summary>
    Task<bool> IsLiveAppointmentOfPatientAsync(
        Guid tenantId,
        Guid appointmentId,
        Guid patientId,
        Guid unitId,
        CancellationToken cancellationToken);

    /// <summary>Appointment of one tenant by id. Unknown ids and ids of other tenants come back as null.</summary>
    Task<AppointmentSummary?> FindAsync(Guid tenantId, Guid appointmentId, CancellationToken cancellationToken);

    /// <summary>The subset of the ids that the clinic cancelled (RN-12), inside the tenant. Ids of other tenants are dropped.</summary>
    Task<IReadOnlySet<Guid>> FilterCancelledByClinicAsync(Guid tenantId, IReadOnlyCollection<Guid> appointmentIds, CancellationToken cancellationToken);
}
