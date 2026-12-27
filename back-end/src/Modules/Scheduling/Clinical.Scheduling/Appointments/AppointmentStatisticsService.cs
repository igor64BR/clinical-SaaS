using Clinical.Organizations.Contracts;
using Clinical.Scheduling.Calendar;
using Clinical.Scheduling.Contracts;
using Clinical.Scheduling.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Scheduling.Appointments;

/// <summary>Runs in its own scope bound to the requested tenant, so RLS applies.</summary>
internal sealed class AppointmentStatisticsService(IServiceScopeFactory scopes, IUnitDirectory units) : IAppointmentStatistics
{
    private static readonly AppointmentStatus[] NotLive =
        [AppointmentStatus.CancelledByPatient, AppointmentStatus.CancelledByClinic, AppointmentStatus.Expired];

    public async Task<AppointmentStatistics> GetAsync(AppointmentStatisticsQuery query, CancellationToken cancellationToken)
    {
        var found = await units.FindUnitsAsync(query.TenantId, [query.UnitId], cancellationToken);
        var unit = found.Count == 0 ? null : found[0];
        if (unit is null || query.ToDate < query.FromDate)
        {
            return new AppointmentStatistics(0, 0, 0, 0, 0, 0, 0, 0, 0, []);
        }

        var calculator = new ScheduleCalculator(TimeZoneInfo.FindSystemTimeZoneById(unit.TimeZone));
        var fromUtc = calculator.ToUtc(query.FromDate, TimeOnly.MinValue);
        var toUtc = calculator.ToUtc(query.ToDate.AddDays(1), TimeOnly.MinValue);

        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = query.TenantId;
        var db = scope.ServiceProvider.GetRequiredService<SchedulingDbContext>();

        var inPeriod = db.Appointments.AsNoTracking()
            .Where(a => a.TenantId == query.TenantId && a.UnitId == query.UnitId && a.StartsAt >= fromUtc && a.StartsAt < toUtc && a.Status != AppointmentStatus.Expired);
        if (query.ClinicianUserId is { } clinician)
        {
            inPeriod = inPeriod.Where(a => a.ClinicianUserId == clinician);
        }

        if (query.ServiceId is { } service)
        {
            inPeriod = inPeriod.Where(a => a.ServiceId == service);
        }

        var rows = await inPeriod
            .Select(a => new Row(a.Id, a.PatientId, a.ClinicianUserId, a.Status, a.StartsAt, a.EndsAt))
            .ToListAsync(cancellationToken);

        var live = rows.Where(r => !NotLive.Contains(r.Status)).ToList();
        var livePatients = live.Select(r => r.PatientId).Distinct().ToList();
        var firstSeen = livePatients.Count == 0
            ? []
            : await db.Appointments.AsNoTracking()
                .Where(a => a.TenantId == query.TenantId && a.UnitId == query.UnitId && livePatients.Contains(a.PatientId) && !NotLive.Contains(a.Status))
                .GroupBy(a => a.PatientId)
                .Select(g => new { PatientId = g.Key, First = g.Min(a => a.StartsAt) })
                .ToListAsync(cancellationToken);

        var completed = rows.Where(r => r.Status == AppointmentStatus.Completed);
        if (query.RevenueClinicianUserId is { } revenueClinician)
        {
            completed = completed.Where(r => r.ClinicianUserId == revenueClinician);
        }

        return new AppointmentStatistics(
            rows.Count,
            rows.Count(r => r.Status == AppointmentStatus.Completed),
            rows.Count(r => r.Status == AppointmentStatus.CancelledByPatient),
            rows.Count(r => r.Status == AppointmentStatus.CancelledByClinic),
            rows.Count(r => r.Status == AppointmentStatus.NoShow),
            rows.Select(r => r.PatientId).Distinct().Count(),
            firstSeen.Count(f => f.First >= fromUtc && f.First < toUtc),
            (long)live.Sum(r => (r.EndsAt - r.StartsAt).TotalMinutes),
            await AvailableMinutesAsync(db, query, calculator, cancellationToken),
            completed.Select(r => r.Id).ToList());
    }

    private static async Task<long> AvailableMinutesAsync(SchedulingDbContext db, AppointmentStatisticsQuery query, ScheduleCalculator calculator, CancellationToken cancellationToken)
    {
        var hours = db.WorkingHours.AsNoTracking().Where(h => h.TenantId == query.TenantId && h.UnitId == query.UnitId);
        var blocks = db.ScheduleBlocks.AsNoTracking()
            .Where(b => b.TenantId == query.TenantId && b.UnitId == query.UnitId && b.Date >= query.FromDate && b.Date <= query.ToDate);
        if (query.ClinicianUserId is { } clinician)
        {
            hours = hours.Where(h => h.ClinicianUserId == clinician);
            blocks = blocks.Where(b => b.ClinicianUserId == null || b.ClinicianUserId == clinician);
        }

        var hourRows = await hours.ToListAsync(cancellationToken);
        var blockRows = await blocks.ToListAsync(cancellationToken);
        var minutes = 0.0;
        foreach (var group in hourRows.GroupBy(h => h.ClinicianUserId))
        {
            var rules = group.Select(h => new HourRule(h.Weekday, h.StartTime, h.EndTime)).ToList();
            var offs = blockRows
                .Where(b => b.ClinicianUserId is null || b.ClinicianUserId == group.Key)
                .Select(b => new DayOff(b.Date, b.StartTime, b.EndTime))
                .ToList();
            for (var date = query.FromDate; date <= query.ToDate; date = date.AddDays(1))
            {
                minutes += calculator.FreeSegments(date, rules, offs).Sum(s => (s.End - s.Start).TotalMinutes);
            }
        }

        return (long)minutes;
    }

    private sealed record Row(Guid Id, Guid PatientId, Guid ClinicianUserId, AppointmentStatus Status, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
}
