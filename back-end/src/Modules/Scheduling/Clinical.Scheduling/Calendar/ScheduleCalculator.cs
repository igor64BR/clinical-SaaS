namespace Clinical.Scheduling.Calendar;

/// <summary>Half-open UTC interval [Start, End).</summary>
public readonly record struct Interval(DateTimeOffset Start, DateTimeOffset End)
{
    public bool Overlaps(Interval other) => Start < other.End && other.Start < End;

    public bool Contains(Interval other) => Start <= other.Start && other.End <= End;
}

/// <summary>Weekly working range in local time. <see cref="Weekday"/>: 0 = Sunday.</summary>
public readonly record struct HourRule(int Weekday, TimeOnly Start, TimeOnly End);

/// <summary>Day off in local time. No times = the whole day.</summary>
public readonly record struct DayOff(DateOnly Date, TimeOnly? Start, TimeOnly? End);

/// <summary>
/// Pure availability maths: working hours minus exceptions minus busy time, in the time zone of the unit.
/// Output is UTC. The grid starts at each working range and steps by the service duration.
/// </summary>
public sealed class ScheduleCalculator(TimeZoneInfo zone)
{
    /// <summary>Working ranges of one local date minus the exceptions of that date, as UTC intervals.</summary>
    public IReadOnlyList<Interval> FreeSegments(DateOnly date, IEnumerable<HourRule> hours, IEnumerable<DayOff> exceptions)
    {
        var segments = hours
            .Where(rule => rule.Weekday == (int)date.DayOfWeek)
            .OrderBy(rule => rule.Start)
            .Select(rule => new Interval(ToUtc(date, rule.Start), ToUtc(date, rule.End)))
            .ToList();
        foreach (var off in exceptions.Where(e => e.Date == date))
        {
            var hole = off is { Start: { } from, End: { } to }
                ? new Interval(ToUtc(date, from), ToUtc(date, to))
                : new Interval(ToUtc(date, TimeOnly.MinValue), ToUtc(date.AddDays(1), TimeOnly.MinValue));
            segments = segments.SelectMany(segment => Subtract(segment, hole)).ToList();
        }

        return segments;
    }

    /// <summary>Bookable start times of the service between two local dates (inclusive), none in the past or on busy time.</summary>
    public IReadOnlyList<Interval> Slots(
        DateOnly from,
        DateOnly to,
        IReadOnlyCollection<HourRule> hours,
        IReadOnlyCollection<DayOff> exceptions,
        IReadOnlyCollection<Interval> busy,
        int durationMinutes,
        DateTimeOffset now)
    {
        var step = TimeSpan.FromMinutes(durationMinutes);
        var slots = new List<Interval>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var free = FreeSegments(date, hours, exceptions);
            foreach (var rule in hours.Where(rule => rule.Weekday == (int)date.DayOfWeek).OrderBy(rule => rule.Start))
            {
                var end = ToUtc(date, rule.End);
                for (var start = ToUtc(date, rule.Start); start + step <= end; start += step)
                {
                    var slot = new Interval(start, start + step);
                    if (start >= now && free.Any(segment => segment.Contains(slot)) && !busy.Any(slot.Overlaps))
                    {
                        slots.Add(slot);
                    }
                }
            }
        }

        return slots;
    }

    /// <summary>True when the whole interval sits inside the working time of its local start date.</summary>
    public bool IsWithinWorkingTime(Interval interval, IEnumerable<HourRule> hours, IEnumerable<DayOff> exceptions)
    {
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(interval.Start, zone).DateTime);
        return FreeSegments(date, hours, exceptions).Any(segment => segment.Contains(interval));
    }

    /// <summary>Local calendar date range that covers a UTC window, widened by a day on each side for safety.</summary>
    public (DateOnly From, DateOnly To) LocalDatesOf(DateTimeOffset from, DateTimeOffset to) =>
        (DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(from, zone).DateTime).AddDays(-1),
         DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(to, zone).DateTime).AddDays(1));

    /// <summary>Local wall time to UTC. A time skipped by a DST jump moves forward one hour; an ambiguous one takes the first occurrence.</summary>
    public DateTimeOffset ToUtc(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(local))
        {
            local = local.AddHours(1);
        }

        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }

    private static IEnumerable<Interval> Subtract(Interval source, Interval hole)
    {
        if (!source.Overlaps(hole))
        {
            yield return source;
            yield break;
        }

        if (source.Start < hole.Start)
        {
            yield return new Interval(source.Start, hole.Start);
        }

        if (hole.End < source.End)
        {
            yield return new Interval(hole.End, source.End);
        }
    }
}
