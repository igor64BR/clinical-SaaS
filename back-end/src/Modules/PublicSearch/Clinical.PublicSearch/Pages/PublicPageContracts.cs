namespace Clinical.PublicSearch.Pages;

public sealed record PublicUnitResponse(
    Guid Id,
    string Name,
    string Street,
    string Number,
    string? Complement,
    string District,
    string City,
    string State,
    string Cep,
    string? Phone,
    string? WhatsApp);

public sealed record PublicServiceResponse(Guid Id, string Name, int DurationMinutes);

public sealed record PublicOrganizationPageResponse(
    string Name,
    string Slug,
    IReadOnlyList<PublicUnitResponse> Units,
    IReadOnlyList<PublicServiceResponse> Services);
