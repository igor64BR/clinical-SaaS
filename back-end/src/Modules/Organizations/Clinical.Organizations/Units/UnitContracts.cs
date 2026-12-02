namespace Clinical.Organizations.Units;

public sealed record UnitRequest(
    string? Name,
    string? Cep,
    string? Street,
    string? Number,
    string? Complement,
    string? District,
    string? City,
    string? State,
    double? Latitude,
    double? Longitude,
    string? Phone,
    string? WhatsApp,
    string? TimeZone,
    string? Specialty);

public sealed record UnitResponse(
    Guid Id,
    string Name,
    bool IsActive,
    string Cep,
    string Street,
    string Number,
    string? Complement,
    string District,
    string City,
    string State,
    double? Latitude,
    double? Longitude,
    string? Phone,
    string? WhatsApp,
    string TimeZone,
    string Specialty);
