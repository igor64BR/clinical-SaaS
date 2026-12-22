using Clinical.Scheduling.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Scheduling.Calendar;

/// <summary>Loads the stored working hours and exceptions of one clinician in one unit as calculator input.</summary>
internal static class ScheduleRules
{
    public static async Task<(List<HourRule> Hours, List<DayOff> Exceptions)> LoadAsync(
        SchedulingDbContext db,
        Guid unitId,
        Guid clinicianId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var hours = await db.WorkingHours.AsNoTracking()
            .Where(hour => hour.UnitId == unitId && hour.ClinicianUserId == clinicianId)
            .Select(hour => new HourRule(hour.Weekday, hour.StartTime, hour.EndTime))
            .ToListAsync(cancellationToken);
        var exceptions = await db.ScheduleBlocks.AsNoTracking()
            .Where(e => e.UnitId == unitId && (e.ClinicianUserId == null || e.ClinicianUserId == clinicianId) && e.Date >= from && e.Date <= to)
            .Select(e => new DayOff(e.Date, e.StartTime, e.EndTime))
            .ToListAsync(cancellationToken);
        return (hours, exceptions);
    }
}
