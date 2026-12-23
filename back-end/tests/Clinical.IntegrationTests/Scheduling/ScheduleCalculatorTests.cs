using Clinical.Scheduling.Calendar;

namespace Clinical.IntegrationTests.Scheduling;

public sealed class ScheduleCalculatorTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    private static readonly DateOnly Monday = new(2027, 3, 1);
    private static readonly DateTimeOffset Past = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly HourRule[] Day =
    [
        new((int)DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0)),
        new((int)DayOfWeek.Monday, new TimeOnly(14, 0), new TimeOnly(16, 0)),
    ];

    private static List<string> Starts(IEnumerable<Interval> slots) => slots.Select(slot => slot.Start.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)).ToList();

    [Fact]
    public void Slots_step_by_the_service_duration_and_leave_the_break_empty()
    {
        var slots = new ScheduleCalculator(SaoPaulo).Slots(Monday, Monday, Day, [], [], 60, Past);

        Assert.Equal(["11:00", "12:00", "13:00", "14:00", "17:00", "18:00"], Starts(slots));
    }

    [Fact]
    public void First_slot_is_in_utc_converted_from_the_unit_time_zone()
    {
        var slots = new ScheduleCalculator(SaoPaulo).Slots(Monday, Monday, Day, [], [], 30, Past);

        Assert.Equal(new DateTimeOffset(2027, 3, 1, 11, 0, 0, TimeSpan.Zero), slots[0].Start);
        Assert.Equal(TimeSpan.FromMinutes(30), slots[0].End - slots[0].Start);
    }

    [Fact]
    public void Duration_that_does_not_fit_the_range_end_is_dropped()
    {
        var slots = new ScheduleCalculator(SaoPaulo).Slots(Monday, Monday, [Day[0]], [], [], 90, Past);

        Assert.Equal(["11:00", "12:30"], Starts(slots));
    }

    [Fact]
    public void Whole_day_exception_removes_every_slot()
    {
        var slots = new ScheduleCalculator(SaoPaulo).Slots(Monday, Monday, Day, [new DayOff(Monday, null, null)], [], 30, Past);

        Assert.Empty(slots);
    }

    [Fact]
    public void Partial_exception_removes_only_the_overlapping_slots()
    {
        var off = new DayOff(Monday, new TimeOnly(9, 0), new TimeOnly(10, 0));

        var slots = new ScheduleCalculator(SaoPaulo).Slots(Monday, Monday, [Day[0]], [off], [], 60, Past);

        Assert.Equal(["11:00", "13:00", "14:00"], Starts(slots));
    }

    [Fact]
    public void Busy_time_removes_overlapping_slots_only()
    {
        var calculator = new ScheduleCalculator(SaoPaulo);
        var busy = new Interval(calculator.ToUtc(Monday, new TimeOnly(9, 0)), calculator.ToUtc(Monday, new TimeOnly(9, 30)));

        var slots = calculator.Slots(Monday, Monday, [Day[0]], [], [busy], 30, Past);

        Assert.DoesNotContain("12:00", Starts(slots));
        Assert.Equal(7, slots.Count);
    }

    [Fact]
    public void Slots_in_the_past_are_dropped()
    {
        var calculator = new ScheduleCalculator(SaoPaulo);
        var now = calculator.ToUtc(Monday, new TimeOnly(9, 30));

        var slots = calculator.Slots(Monday, Monday, [Day[0]], [], [], 60, now);

        Assert.Equal(["13:00", "14:00"], Starts(slots));
    }

    [Fact]
    public void Other_weekdays_have_no_slots()
    {
        var slots = new ScheduleCalculator(SaoPaulo).Slots(Monday.AddDays(1), Monday.AddDays(1), Day, [], [], 30, Past);

        Assert.Empty(slots);
    }

    [Fact]
    public void Working_time_check_needs_the_whole_interval_inside_one_range()
    {
        var calculator = new ScheduleCalculator(SaoPaulo);
        Interval At(int h, int m, int minutes) => new(calculator.ToUtc(Monday, new TimeOnly(h, m)), calculator.ToUtc(Monday, new TimeOnly(h, m)).AddMinutes(minutes));

        Assert.True(calculator.IsWithinWorkingTime(At(8, 0, 30), Day, []));
        Assert.True(calculator.IsWithinWorkingTime(At(11, 30, 30), Day, []));
        Assert.False(calculator.IsWithinWorkingTime(At(11, 45, 30), Day, []));
        Assert.False(calculator.IsWithinWorkingTime(At(12, 0, 30), Day, []));
        Assert.False(calculator.IsWithinWorkingTime(At(8, 0, 30), Day, [new DayOff(Monday, new TimeOnly(8, 15), new TimeOnly(8, 20))]));
    }

    [Fact]
    public void Local_time_skipped_by_a_dst_jump_moves_forward()
    {
        var newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var calculator = new ScheduleCalculator(newYork);

        var utc = calculator.ToUtc(new DateOnly(2027, 3, 14), new TimeOnly(2, 30));

        Assert.Equal(new DateTimeOffset(2027, 3, 14, 7, 30, 0, TimeSpan.Zero), utc);
    }

    [Fact]
    public void Ambiguous_local_time_takes_the_first_occurrence()
    {
        var newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

        var utc = new ScheduleCalculator(newYork).ToUtc(new DateOnly(2027, 11, 7), new TimeOnly(1, 30));

        Assert.Equal(new DateTimeOffset(2027, 11, 7, 5, 30, 0, TimeSpan.Zero), utc);
    }
}
