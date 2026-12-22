namespace Clinical.Scheduling.Hours;

/// <summary>One weekly range. <paramref name="DayOfWeek"/>: 0 = Sunday. Times are <c>HH:mm</c> in the time zone of the unit.</summary>
public sealed record WorkingRange(int DayOfWeek, string Start, string End);

public sealed record WorkingHoursRequest(Guid? UnitId, Guid? ClinicianId, IReadOnlyList<WorkingRange>? Ranges);

public sealed record WorkingHoursResponse(Guid UnitId, Guid ClinicianId, IReadOnlyList<WorkingRange> Ranges);

/// <summary>No clinician = the whole unit. No times = the whole day.</summary>
public sealed record ExceptionRequest(Guid? UnitId, Guid? ClinicianId, DateOnly? Date, string? Start, string? End, string? Reason);

public sealed record ExceptionResponse(Guid Id, Guid UnitId, Guid? ClinicianId, DateOnly Date, string? Start, string? End, string? Reason);
