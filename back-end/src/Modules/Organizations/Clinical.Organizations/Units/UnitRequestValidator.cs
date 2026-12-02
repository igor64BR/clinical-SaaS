using System.Text.RegularExpressions;

namespace Clinical.Organizations.Units;

/// <summary>Field rules of RF-ORG-02: UF list, E.164 phones, IANA time zone, CEP, coordinates.</summary>
internal static partial class UnitRequestValidator
{
    public const string DentistrySpecialty = "dentistry";

    private static readonly HashSet<string> States = new(StringComparer.Ordinal)
    {
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA",
        "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO",
    };

    public static Dictionary<string, string[]> Validate(UnitRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        Required(errors, "name", request.Name, 200);
        Required(errors, "street", request.Street, 200);
        Required(errors, "number", request.Number, 20);
        Required(errors, "district", request.District, 100);
        Required(errors, "city", request.City, 100);
        if (request.Complement is { Length: > 100 })
        {
            errors["complement"] = ["Complement must have at most 100 characters."];
        }

        if (NormalizeCep(request.Cep) is null)
        {
            errors["cep"] = ["CEP must have 8 digits."];
        }

        if (request.State is null || !States.Contains(request.State))
        {
            errors["state"] = ["State must be a valid UF."];
        }

        if ((request.Latitude is null) != (request.Longitude is null))
        {
            errors["latitude"] = ["Latitude and longitude must be sent together."];
        }
        else if (request.Latitude is < -90 or > 90)
        {
            errors["latitude"] = ["Latitude must be between -90 and 90."];
        }

        if (request.Longitude is < -180 or > 180)
        {
            errors["longitude"] = ["Longitude must be between -180 and 180."];
        }

        Phone(errors, "phone", request.Phone);
        Phone(errors, "whatsApp", request.WhatsApp);

        if (string.IsNullOrWhiteSpace(request.TimeZone) || !TimeZoneInfo.TryFindSystemTimeZoneById(request.TimeZone, out _))
        {
            errors["timeZone"] = ["Time zone must be a valid IANA id."];
        }

        if (request.Specialty != DentistrySpecialty)
        {
            errors["specialty"] = [$"Specialty must be '{DentistrySpecialty}'."];
        }

        return errors;
    }

    public static string? NormalizeCep(string? cep)
    {
        var digits = cep is null ? string.Empty : new string([.. cep.Where(char.IsAsciiDigit)]);
        return digits.Length == 8 && cep!.All(c => char.IsAsciiDigit(c) || c == '-') ? digits : null;
    }

    private static void Required(Dictionary<string, string[]> errors, string field, string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[field] = [$"{field} is required."];
        }
        else if (value.Length > max)
        {
            errors[field] = [$"{field} must have at most {max} characters."];
        }
    }

    private static void Phone(Dictionary<string, string[]> errors, string field, string? value)
    {
        if (!string.IsNullOrEmpty(value) && !E164().IsMatch(value))
        {
            errors[field] = [$"{field} must be in E.164 format (e.g. +5511987654321)."];
        }
    }

    [GeneratedRegex(@"^\+[1-9]\d{7,14}$")]
    private static partial Regex E164();
}
