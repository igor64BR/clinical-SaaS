using Clinical.SharedKernel.Persistence;

namespace Clinical.Scheduling;

/// <summary>One weekly working range of a clinician in a unit, in the local time of the unit. A break is the gap between two ranges.</summary>
public sealed class WorkingHour : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid UnitId { get; set; }

    public Guid ClinicianUserId { get; set; }

    /// <summary>0 = Sunday ... 6 = Saturday (<see cref="DayOfWeek"/>).</summary>
    public int Weekday { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }
}

/// <summary>A day off or holiday. No clinician = the whole unit. No times = the whole day.</summary>
public sealed class ScheduleBlock : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid UnitId { get; set; }

    public Guid? ClinicianUserId { get; set; }

    /// <summary>Local date in the time zone of the unit.</summary>
    public DateOnly Date { get; set; }

    public TimeOnly? StartTime { get; set; }

    public TimeOnly? EndTime { get; set; }

    public string? Reason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid CreatedBy { get; set; }
}

/// <summary>Scheduling rules of one unit. No row = defaults (<see cref="UnitPolicyDefaults"/>).</summary>
public sealed class UnitPolicy : ITenantOwned
{
    public Guid TenantId { get; set; }

    public Guid UnitId { get; set; }

    /// <summary>Initial status of an appointment the patient books alone: <c>Confirmed</c> or <c>AwaitingConfirmation</c>.</summary>
    public string SelfBookingMode { get; set; } = UnitPolicyDefaults.SelfBookingMode;

    /// <summary>Hours before the start up to which the patient may cancel or reschedule.</summary>
    public int MinNoticeHours { get; set; } = UnitPolicyDefaults.MinNoticeHours;

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid UpdatedBy { get; set; }
}

public static class UnitPolicyDefaults
{
    public const string Confirmed = "Confirmed";
    public const string AwaitingConfirmation = "AwaitingConfirmation";
    public const string SelfBookingMode = AwaitingConfirmation;
    public const int MinNoticeHours = 24;
    public const int MaxNoticeHours = 168;
}

/// <summary>
/// Appointment of a patient with a clinician. Holds ids and a service name snapshot only: no clinical data.
/// Overlap of blocking statuses is rejected by an exclusion constraint in the database.
/// </summary>
public sealed class Appointment : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid UnitId { get; set; }

    public Guid ClinicianUserId { get; set; }

    public Guid PatientId { get; set; }

    public Guid ServiceId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public DateTimeOffset StartsAt { get; set; }

    public DateTimeOffset EndsAt { get; set; }

    public AppointmentStatus Status { get; set; }

    public string? CancelReason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    /// <summary>Postgres system column <c>xmin</c>: optimistic concurrency for status changes.</summary>
    public uint Xmin { get; set; }
}
