using System.Text.RegularExpressions;
using Clinical.Patients.Security;

namespace Clinical.Patients.Registry;

/// <summary>Field level rules. Error keys are the JSON property names of the request.</summary>
public static partial class PatientRequestValidator
{
    private static readonly DateOnly OldestBirthDate = new(1900, 1, 1);

    public static Dictionary<string, string[]> Validate(PatientRequest request, DateOnly today, bool requireCpf = true)
    {
        var errors = Validate(request.FullName, request.SocialName, request.BirthDate, request.Email, request.Mobile, request.Address, today);
        if (requireCpf)
        {
            Cpf(errors, request.Cpf);
        }

        return errors;
    }

    public static Dictionary<string, string[]> Validate(PatientUpdateRequest request, DateOnly today) =>
        Validate(request.FullName, request.SocialName, request.BirthDate, request.Email, request.Mobile, request.Address, today);

    public static Dictionary<string, string[]> ValidateDocument(DocumentChangeRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        Cpf(errors, request.Cpf);
        return errors;
    }

    public static bool IsMinor(DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year;
        if (birthDate.AddYears(age) > today)
        {
            age--;
        }

        return age < 18;
    }

    private static Dictionary<string, string[]> Validate(
        string? fullName,
        string? socialName,
        DateOnly? birthDate,
        string? email,
        string? mobile,
        AddressDto? address,
        DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 200)
        {
            errors["fullName"] = ["Full name is required and up to 200 characters."];
        }

        if (socialName is { Length: > 200 })
        {
            errors["socialName"] = ["Social name is up to 200 characters."];
        }

        if (birthDate is null || birthDate > today || birthDate < OldestBirthDate)
        {
            errors["birthDate"] = ["Birth date is required and must be a past date."];
        }

        if (!string.IsNullOrWhiteSpace(email) && (email.Length > 254 || !EmailPattern().IsMatch(email)))
        {
            errors["email"] = ["Email is invalid."];
        }

        if (PatientIdentifiers.NormalizeMobile(mobile) is null)
        {
            errors["mobile"] = ["Mobile phone is required and must be a valid number."];
        }

        if (address is not null)
        {
            Address(errors, address);
        }

        return errors;
    }

    private static void Cpf(Dictionary<string, string[]> errors, string? cpf)
    {
        if (PatientIdentifiers.NormalizeCpf(cpf) is null)
        {
            errors["cpf"] = ["CPF is required and must be valid."];
        }
    }

    private static void Address(Dictionary<string, string[]> errors, AddressDto address)
    {
        var cepDigits = new string((address.Cep ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        if (!string.IsNullOrEmpty(address.Cep) && cepDigits.Length != 8)
        {
            errors["address.cep"] = ["CEP must have 8 digits."];
        }

        if (!string.IsNullOrEmpty(address.State) && !StatePattern().IsMatch(address.State))
        {
            errors["address.state"] = ["State must be a two letter code."];
        }

        if (Exceeds(address.Street, 200) || Exceeds(address.Number, 20) || Exceeds(address.Complement, 100)
            || Exceeds(address.District, 100) || Exceeds(address.City, 100))
        {
            errors["address"] = ["An address field is too long."];
        }
    }

    private static bool Exceeds(string? value, int max) => value is not null && value.Length > max;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();

    [GeneratedRegex("^[A-Z]{2}$")]
    private static partial Regex StatePattern();
}
