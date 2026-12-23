namespace Clinical.Scheduling.Appointments;

/// <summary>Registry data only. Fields are null when the patient could not be resolved.</summary>
public sealed record PatientBrief(Guid Id, string? FullName, string? SocialName, string? Mobile);

public sealed record CreateAppointmentRequest(Guid? UnitId, Guid? ClinicianId, Guid? PatientId, Guid? ServiceId, DateTimeOffset? StartsAt, bool? Confirmed);

public sealed record RescheduleRequest(DateTimeOffset? StartsAt, Guid? ClinicianId);

/// <param name="CancelledBy"><c>clinic</c> or <c>patient</c>.</param>
public sealed record CancelRequest(string? CancelledBy, string? Reason);

public sealed record AppointmentResponse(
    Guid Id,
    Guid UnitId,
    Guid ClinicianId,
    Guid ServiceId,
    string ServiceName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    string? CancelReason,
    PatientBrief Patient);
