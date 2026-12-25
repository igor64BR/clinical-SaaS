using Clinical.Patients.Security;

namespace Clinical.Patients.Registry;

internal static class PatientMapper
{
    public static string SearchNameOf(string fullName, string? socialName) =>
        PatientIdentifiers.NormalizeName($"{fullName} {socialName}");

    public static AddressDto? AddressOf(Patient patient) =>
        patient.Cep is null && patient.Street is null && patient.City is null
            ? null
            : new AddressDto(patient.Cep, patient.Street, patient.Number, patient.Complement, patient.District, patient.City, patient.State);

    public static void ApplyAddress(Patient patient, AddressDto? address)
    {
        patient.Cep = address?.Cep is { Length: > 0 } cep ? new string(cep.Where(char.IsAsciiDigit).ToArray()) : null;
        patient.Street = Clean(address?.Street);
        patient.Number = Clean(address?.Number);
        patient.Complement = Clean(address?.Complement);
        patient.District = Clean(address?.District);
        patient.City = Clean(address?.City);
        patient.State = Clean(address?.State);
    }

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static PatientResponse ToResponse(Patient patient, IFieldProtector protector, DateOnly today, IReadOnlyList<GuardianshipResponse> guardians) =>
        new(
            patient.Id,
            patient.FullName,
            patient.SocialName,
            patient.AnonymizedAt is null ? protector.Unprotect(patient.TenantId, patient.CpfCipher) : string.Empty,
            patient.BirthDate,
            PatientRequestValidator.IsMinor(patient.BirthDate, today),
            patient.Email,
            patient.AnonymizedAt is null ? protector.Unprotect(patient.TenantId, patient.MobileCipher) : string.Empty,
            AddressOf(patient),
            patient.OriginUnitId,
            patient.UserId,
            guardians,
            patient.NeedsGuardian);
}
