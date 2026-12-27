namespace Clinical.Scheduling.Contracts;

/// <summary>
/// What to count. Dates are local dates of the unit, both inclusive; the module turns them into UTC with the time zone of the unit.
/// <see cref="RevenueClinicianUserId"/> only narrows <see cref="AppointmentStatistics.CompletedAppointmentIds"/>.
/// </summary>
public sealed record AppointmentStatisticsQuery(
    Guid TenantId,
    Guid UnitId,
    DateOnly FromDate,
    DateOnly ToDate,
    Guid? ClinicianUserId,
    Guid? ServiceId,
    Guid? RevenueClinicianUserId);

/// <summary>Aggregates only: counts, minutes and ids. No patient identity, no clinical data.</summary>
public sealed record AppointmentStatistics(
    int Scheduled,
    int Completed,
    int CancelledByPatient,
    int CancelledByClinic,
    int NoShow,
    int DistinctPatients,
    int NewPatients,
    long BookedMinutes,
    long AvailableMinutes,
    IReadOnlyList<Guid> CompletedAppointmentIds);

/// <summary>Appointment aggregates for other modules (no table access across modules).</summary>
public interface IAppointmentStatistics
{
    /// <summary>Aggregates of one unit in one tenant. A unit of another tenant or an unknown unit yields zeros.</summary>
    Task<AppointmentStatistics> GetAsync(AppointmentStatisticsQuery query, CancellationToken cancellationToken);
}
