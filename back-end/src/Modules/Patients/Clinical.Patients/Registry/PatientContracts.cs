namespace Clinical.Patients.Registry;

public sealed record AddressDto(string? Cep, string? Street, string? Number, string? Complement, string? District, string? City, string? State);

public sealed record PatientRequest(
    string? FullName,
    string? SocialName,
    string? Cpf,
    DateOnly? BirthDate,
    string? Email,
    string? Mobile,
    AddressDto? Address,
    Guid? GuardianPatientId);

/// <summary>Edit payload. The CPF is not here: it changes only through <c>PUT /document</c>.</summary>
public sealed record PatientUpdateRequest(
    string? FullName,
    string? SocialName,
    DateOnly? BirthDate,
    string? Email,
    string? Mobile,
    AddressDto? Address);

public sealed record DocumentChangeRequest(string? Cpf);

public sealed record GuardianRequest(Guid? GuardianPatientId);

public sealed record GuardianshipResponse(Guid GuardianPatientId, string GuardianName, string Status, DateTimeOffset? VerifiedAt);

public sealed record PatientResponse(
    Guid Id,
    string FullName,
    string? SocialName,
    string Cpf,
    DateOnly BirthDate,
    bool IsMinor,
    string? Email,
    string Mobile,
    AddressDto? Address,
    Guid OriginUnitId,
    Guid? UserId,
    IReadOnlyList<GuardianshipResponse> Guardians,
    bool NeedsGuardian);

public sealed record PatientSummary(Guid Id, string FullName, string? SocialName, DateOnly BirthDate);

/// <summary>One slice of a keyset paginated list. A null <see cref="NextCursor"/> means the end.</summary>
public sealed record PatientPage(IReadOnlyList<PatientSummary> Items, string? NextCursor);
