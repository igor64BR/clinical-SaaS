namespace Clinical.Catalog.Services;

public static class ServiceRequestValidator
{
    public const int MaxNameLength = 120;
    public const int MinDuration = 5;
    public const int MaxDuration = 480;
    public const decimal MaxPrice = 9_999_999.99m;
    public const int MaxCliniciansPerCall = 100;

    public static Dictionary<string, string[]> Validate(ServiceRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var name = request.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
        {
            errors["name"] = [$"Name is required and must have at most {MaxNameLength} characters."];
        }

        if (request.DurationMinutes is not { } duration || duration is < MinDuration or > MaxDuration)
        {
            errors["durationMinutes"] = [$"Duration must be between {MinDuration} and {MaxDuration} minutes."];
        }

        if (request.Price is not { } price || price < 0 || price > MaxPrice || decimal.Round(price, 2) != price)
        {
            errors["price"] = ["Price must be between 0 and 9999999.99 with at most 2 decimal places."];
        }

        return errors;
    }

    public static Dictionary<string, string[]> Validate(ClinicianSetRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.UnitId is null || request.UnitId == Guid.Empty)
        {
            errors["unitId"] = ["Unit is required."];
        }

        if (request.ClinicianIds is null || request.ClinicianIds.Count > MaxCliniciansPerCall || request.ClinicianIds.Any(id => id == Guid.Empty))
        {
            errors["clinicianIds"] = [$"Clinician list is required, with valid ids and at most {MaxCliniciansPerCall} items."];
        }

        return errors;
    }

    public static string KeyOf(string name) => name.Trim().ToLowerInvariant();
}
