using Microsoft.AspNetCore.Http;

namespace Clinical.Scheduling;

/// <summary>Shared problem responses. Bodies carry a stable machine code and never personal data.</summary>
internal static class SchedulingResults
{
    public static IResult Conflict(string code, string detail) =>
        Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: detail, extensions: new Dictionary<string, object?> { ["code"] = code });

    /// <summary>The caller is well formed and allowed, but a business window rule blocks the change.</summary>
    public static IResult Unprocessable(string code, string detail, IReadOnlyDictionary<string, object?>? extra = null)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = code };
        foreach (var (key, value) in extra ?? new Dictionary<string, object?>())
        {
            extensions[key] = value;
        }

        return Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "Unprocessable", detail: detail, extensions: extensions);
    }

    public static IResult Forbidden() =>
        Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");

    public static IResult Invalid(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>Guards date maths (UTC conversion, AddDays) from overflow on absurd input.</summary>
    public static bool IsSaneYear(int year) => year is >= 2000 and <= 2100;

    /// <summary>Strict 24 hour <c>HH:mm</c>, the only time format of the API.</summary>
    public static bool TryParseTime(string? text, out TimeOnly time) =>
        TimeOnly.TryParseExact(text, "HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out time);

    public static string FormatTime(TimeOnly time) => time.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
}
