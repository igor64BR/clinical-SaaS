namespace Clinical.Scheduling.Contracts;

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
}
