namespace Clinical.Catalog.Services;

public sealed record ServiceRequest(string? Name, int? DurationMinutes, decimal? Price);

public sealed record ClinicianSetRequest(Guid? UnitId, IReadOnlyList<Guid>? ClinicianIds);

public sealed record UnitClinicians(Guid UnitId, IReadOnlyList<Guid> ClinicianIds);

public sealed record ServiceResponse(
    Guid Id,
    string Name,
    int DurationMinutes,
    decimal Price,
    bool IsActive,
    IReadOnlyList<UnitClinicians> Clinicians);
