namespace Clinical.Indicators;

/// <summary>
/// Metrics of one period. When <see cref="Suppressed"/> is true every metric is null (k &lt; 5, RN-30).
/// Revenue and ticket are null for the secretary.
/// </summary>
public sealed record PeriodIndicators(
    DateOnly From,
    DateOnly To,
    bool Suppressed,
    int? Scheduled,
    int? Completed,
    int? CancelledByPatient,
    int? CancelledByClinic,
    int? NoShows,
    decimal? OccupancyPercent,
    long? RevenueCents,
    long? AverageTicketCents,
    int? NewPatients);

/// <summary>Role the numbers were scoped for: <c>admin</c>, <c>clinician</c> or <c>secretary</c>.</summary>
public sealed record IndicatorsResponse(string Period, string Role, PeriodIndicators Current, PeriodIndicators Previous);

public sealed record IndicatorPreferencesResponse(string Period, Guid? ClinicianUserId, Guid? ServiceId, DateOnly? From, DateOnly? To);

public sealed record IndicatorPreferencesRequest(string? Period, Guid? ClinicianUserId, Guid? ServiceId, DateOnly? From, DateOnly? To);
