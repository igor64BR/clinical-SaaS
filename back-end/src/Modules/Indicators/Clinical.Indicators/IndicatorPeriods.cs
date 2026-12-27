namespace Clinical.Indicators;

/// <summary>Wire names of the periods the dashboard offers.</summary>
public static class IndicatorPeriods
{
    public const string Week = "week";
    public const string Month = "month";
    public const string Quarter = "quarter";
    public const string Semester = "semester";
    public const string Year = "year";
    public const string Custom = "custom";

    public const int MaxCustomDays = 366;

    public static IReadOnlyList<string> All { get; } = [Week, Month, Quarter, Semester, Year, Custom];
}

/// <summary>Both ends are local dates of the unit, inclusive.</summary>
public readonly record struct DateRange(DateOnly From, DateOnly To)
{
    public int Days => To.DayNumber - From.DayNumber + 1;
}

public enum PeriodError
{
    None,
    UnknownPeriod,
    CustomNeedsDates,
    CustomEndBeforeStart,
    CustomTooLong,
}

/// <summary>Pure calendar maths. Weeks start on Monday; the previous period of a calendar period is the previous calendar period, of a custom one the same number of days right before.</summary>
public static class PeriodCalculator
{
    public static PeriodError TryResolve(string? period, DateOnly reference, DateOnly? from, DateOnly? to, out DateRange current, out DateRange previous)
    {
        current = previous = default;
        switch (period)
        {
            case IndicatorPeriods.Week:
                current = WeekOf(reference);
                previous = WeekOf(reference.AddDays(-7));
                return PeriodError.None;
            case IndicatorPeriods.Month:
                current = Span(reference, 1);
                previous = Span(reference.AddMonths(-1), 1);
                return PeriodError.None;
            case IndicatorPeriods.Quarter:
                current = Span(reference, 3);
                previous = Span(reference.AddMonths(-3), 3);
                return PeriodError.None;
            case IndicatorPeriods.Semester:
                current = Span(reference, 6);
                previous = Span(reference.AddMonths(-6), 6);
                return PeriodError.None;
            case IndicatorPeriods.Year:
                current = Span(reference, 12);
                previous = Span(reference.AddYears(-1), 12);
                return PeriodError.None;
            case IndicatorPeriods.Custom:
                if (from is not { } start || to is not { } end)
                {
                    return PeriodError.CustomNeedsDates;
                }

                if (end < start)
                {
                    return PeriodError.CustomEndBeforeStart;
                }

                current = new DateRange(start, end);
                if (current.Days > IndicatorPeriods.MaxCustomDays)
                {
                    return PeriodError.CustomTooLong;
                }

                previous = new DateRange(start.AddDays(-current.Days), start.AddDays(-1));
                return PeriodError.None;
            default:
                return PeriodError.UnknownPeriod;
        }
    }

    private static DateRange WeekOf(DateOnly date)
    {
        var monday = date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
        return new DateRange(monday, monday.AddDays(6));
    }

    /// <summary>Calendar block of <paramref name="months"/> months (1, 3, 6 or 12) that holds the date.</summary>
    private static DateRange Span(DateOnly date, int months)
    {
        var startMonth = ((date.Month - 1) / months * months) + 1;
        var start = new DateOnly(date.Year, startMonth, 1);
        return new DateRange(start, start.AddMonths(months).AddDays(-1));
    }
}
