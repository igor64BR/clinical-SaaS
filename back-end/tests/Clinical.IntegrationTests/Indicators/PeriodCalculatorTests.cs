using Clinical.Indicators;

namespace Clinical.IntegrationTests.Indicators;

public sealed class PeriodCalculatorTests
{
    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    private static (DateRange Current, DateRange Previous) Resolve(string period, DateOnly reference, DateOnly? from = null, DateOnly? to = null)
    {
        Assert.Equal(PeriodError.None, PeriodCalculator.TryResolve(period, reference, from, to, out var current, out var previous));
        return (current, previous);
    }

    [Fact]
    public void Week_starts_on_monday_and_a_sunday_belongs_to_the_week_that_ends_with_it()
    {
        var (current, previous) = Resolve("week", D(2027, 1, 3)); // Sunday

        Assert.Equal(new DateRange(D(2026, 12, 28), D(2027, 1, 3)), current);
        Assert.Equal(new DateRange(D(2026, 12, 21), D(2026, 12, 27)), previous);
    }

    [Fact]
    public void Week_of_a_monday_starts_that_day()
    {
        Assert.Equal(new DateRange(D(2027, 3, 1), D(2027, 3, 7)), Resolve("week", D(2027, 3, 1)).Current);
    }

    [Fact]
    public void Month_compares_with_the_calendar_month_before_across_a_year_and_leap_february()
    {
        Assert.Equal((new DateRange(D(2027, 3, 1), D(2027, 3, 31)), new DateRange(D(2027, 2, 1), D(2027, 2, 28))), Resolve("month", D(2027, 3, 31)));
        Assert.Equal(new DateRange(D(2028, 2, 1), D(2028, 2, 29)), Resolve("month", D(2028, 3, 1)).Previous);
        Assert.Equal(new DateRange(D(2026, 12, 1), D(2026, 12, 31)), Resolve("month", D(2027, 1, 10)).Previous);
    }

    [Theory]
    [InlineData(2027, 2, 14, 2027, 1, 1, 2027, 3, 31, 2026, 10, 1, 2026, 12, 31)]
    [InlineData(2027, 12, 31, 2027, 10, 1, 2027, 12, 31, 2027, 7, 1, 2027, 9, 30)]
    public void Quarter_is_a_calendar_quarter(int y, int m, int d, int cy, int cm, int cd, int ey, int em, int ed, int py, int pm, int pd, int qy, int qm, int qd)
    {
        var (current, previous) = Resolve("quarter", D(y, m, d));

        Assert.Equal(new DateRange(D(cy, cm, cd), D(ey, em, ed)), current);
        Assert.Equal(new DateRange(D(py, pm, pd), D(qy, qm, qd)), previous);
    }

    [Fact]
    public void Semester_and_year_are_calendar_blocks()
    {
        Assert.Equal((new DateRange(D(2027, 7, 1), D(2027, 12, 31)), new DateRange(D(2027, 1, 1), D(2027, 6, 30))), Resolve("semester", D(2027, 8, 9)));
        Assert.Equal((new DateRange(D(2027, 1, 1), D(2027, 6, 30)), new DateRange(D(2026, 7, 1), D(2026, 12, 31))), Resolve("semester", D(2027, 1, 1)));
        Assert.Equal((new DateRange(D(2027, 1, 1), D(2027, 12, 31)), new DateRange(D(2026, 1, 1), D(2026, 12, 31))), Resolve("year", D(2027, 6, 30)));
    }

    [Fact]
    public void Custom_previous_period_has_the_same_number_of_days_right_before()
    {
        var (current, previous) = Resolve("custom", D(2027, 5, 1), D(2027, 3, 10), D(2027, 3, 16));

        Assert.Equal(new DateRange(D(2027, 3, 10), D(2027, 3, 16)), current);
        Assert.Equal(new DateRange(D(2027, 3, 3), D(2027, 3, 9)), previous);
        Assert.Equal(previous.Days, current.Days);
    }

    [Fact]
    public void Custom_limits_are_366_days_inclusive_and_dates_are_required()
    {
        Assert.Equal(PeriodError.None, PeriodCalculator.TryResolve("custom", D(2027, 1, 1), D(2027, 1, 1), D(2028, 1, 1), out _, out _));
        Assert.Equal(PeriodError.CustomTooLong, PeriodCalculator.TryResolve("custom", D(2027, 1, 1), D(2027, 1, 1), D(2028, 1, 2), out _, out _));
        Assert.Equal(PeriodError.CustomEndBeforeStart, PeriodCalculator.TryResolve("custom", D(2027, 1, 1), D(2027, 1, 2), D(2027, 1, 1), out _, out _));
        Assert.Equal(PeriodError.CustomNeedsDates, PeriodCalculator.TryResolve("custom", D(2027, 1, 1), null, D(2027, 1, 1), out _, out _));
        Assert.Equal(PeriodError.UnknownPeriod, PeriodCalculator.TryResolve("decade", D(2027, 1, 1), null, null, out _, out _));
        Assert.Equal(PeriodError.UnknownPeriod, PeriodCalculator.TryResolve(null, D(2027, 1, 1), null, null, out _, out _));
    }
}
