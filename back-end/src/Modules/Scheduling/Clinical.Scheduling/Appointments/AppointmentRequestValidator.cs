namespace Clinical.Scheduling.Appointments;

public static class AppointmentRequestValidator
{
    public const int MaxReasonLength = 200;
    public const int MaxWindowDays = 31;
    public const int MaxMonthsAhead = 24;
    public const string ByClinic = "clinic";
    public const string ByPatient = "patient";

    public static Dictionary<string, string[]> Validate(CreateAppointmentRequest request, DateTimeOffset now)
    {
        var errors = new Dictionary<string, string[]>();
        Require(errors, "unitId", request.UnitId);
        Require(errors, "clinicianId", request.ClinicianId);
        Require(errors, "patientId", request.PatientId);
        Require(errors, "serviceId", request.ServiceId);
        ValidateStart(errors, request.StartsAt, now);
        return errors;
    }

    public static Dictionary<string, string[]> Validate(RescheduleRequest request, DateTimeOffset now)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.ClinicianId == Guid.Empty)
        {
            errors["clinicianId"] = ["Clinician must be a valid id or omitted."];
        }

        ValidateStart(errors, request.StartsAt, now);
        return errors;
    }

    public static Dictionary<string, string[]> Validate(CancelRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.CancelledBy is not (ByClinic or ByPatient))
        {
            errors["cancelledBy"] = [$"Must be '{ByClinic}' or '{ByPatient}'."];
        }

        var reason = request.Reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > MaxReasonLength)
        {
            errors["reason"] = [$"Reason is required and must have at most {MaxReasonLength} characters."];
        }

        return errors;
    }

    private static void Require(Dictionary<string, string[]> errors, string field, Guid? value)
    {
        if (value is null || value == Guid.Empty)
        {
            errors[field] = [$"{field} is required."];
        }
    }

    private static void ValidateStart(Dictionary<string, string[]> errors, DateTimeOffset? startsAt, DateTimeOffset now)
    {
        if (startsAt is not { } start || start <= now || start > now.AddMonths(MaxMonthsAhead))
        {
            errors["startsAt"] = [$"Start is required, must be in the future and within {MaxMonthsAhead} months."];
        }
    }
}
