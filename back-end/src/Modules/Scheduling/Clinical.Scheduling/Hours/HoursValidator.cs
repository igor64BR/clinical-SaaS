namespace Clinical.Scheduling.Hours;

public static class HoursValidator
{
    public const int MaxRanges = 28;
    public const int MaxReasonLength = 120;
    public const int MaxExceptionWindowDays = 366;

    public static Dictionary<string, string[]> Validate(WorkingHoursRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.UnitId is null || request.UnitId == Guid.Empty)
        {
            errors["unitId"] = ["Unit is required."];
        }

        if (request.ClinicianId is null || request.ClinicianId == Guid.Empty)
        {
            errors["clinicianId"] = ["Clinician is required."];
        }

        if (request.Ranges is null || request.Ranges.Count > MaxRanges)
        {
            errors["ranges"] = [$"Ranges are required, at most {MaxRanges}."];
            return errors;
        }

        var parsed = new List<(int Day, TimeOnly Start, TimeOnly End)>();
        foreach (var range in request.Ranges)
        {
            if (range.DayOfWeek is < 0 or > 6
                || !SchedulingResults.TryParseTime(range.Start, out var start)
                || !SchedulingResults.TryParseTime(range.End, out var end)
                || end <= start)
            {
                errors["ranges"] = ["Each range needs a day of week from 0 to 6 and HH:mm times where the end is after the start."];
                return errors;
            }

            parsed.Add((range.DayOfWeek, start, end));
        }

        var overlap = parsed
            .GroupBy(range => range.Day)
            .Any(day => day.OrderBy(range => range.Start).Zip(day.OrderBy(range => range.Start).Skip(1)).Any(pair => pair.Second.Start < pair.First.End));
        if (overlap)
        {
            errors["ranges"] = ["Ranges of the same day must not overlap."];
        }

        return errors;
    }

    public static Dictionary<string, string[]> Validate(ExceptionRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.UnitId is null || request.UnitId == Guid.Empty)
        {
            errors["unitId"] = ["Unit is required."];
        }

        if (request.ClinicianId == Guid.Empty)
        {
            errors["clinicianId"] = ["Clinician must be a valid id or omitted for the whole unit."];
        }

        if (request.Date is not { } date || !SchedulingResults.IsSaneYear(date.Year))
        {
            errors["date"] = ["Date is required and must be between the years 2000 and 2100."];
        }

        var hasStart = request.Start is not null;
        var hasEnd = request.End is not null;
        if (hasStart != hasEnd
            || (hasStart && (!SchedulingResults.TryParseTime(request.Start, out var start) || !SchedulingResults.TryParseTime(request.End, out var end) || end <= start)))
        {
            errors["start"] = ["Send both HH:mm times with the end after the start, or none for the whole day."];
        }

        if (request.Reason is { Length: > MaxReasonLength })
        {
            errors["reason"] = [$"Reason must have at most {MaxReasonLength} characters."];
        }

        return errors;
    }
}
