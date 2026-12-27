using Clinical.Identity.Contracts;
using Clinical.Indicators.Persistence;
using Clinical.Organizations.Contracts;
using Clinical.Payments.Contracts;
using Clinical.Scheduling.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Indicators;

public sealed record IndicatorsScope(Guid TenantId, Guid UnitId, Guid UserId);

public sealed class IndicatorsService(
    ICurrentUser currentUser,
    IUserAccess userAccess,
    IUnitDirectory units,
    IAppointmentStatistics statistics,
    IRevenueDirectory revenue,
    IndicatorsDbContext db,
    TimeProvider clock)
{
    /// <summary>Distinct patients (any appointment in the period) below which an admin view is hidden (RN-30, RN-36).</summary>
    public const int MinPatientsForFilteredView = 5;

    public const string Admin = "admin";
    public const string Clinician = "clinician";
    public const string Secretary = "secretary";

    public IndicatorsScope? Scope =>
        currentUser is { UserId: { } userId, TenantId: { } tenantId, UnitId: { } unitId } ? new IndicatorsScope(tenantId, unitId, userId) : null;

    /// <summary>Today in the time zone of the unit. Null when the unit does not exist in the tenant.</summary>
    public async Task<DateOnly?> TodayAsync(IndicatorsScope scope, CancellationToken cancellationToken)
    {
        var found = await units.FindUnitsAsync(scope.TenantId, [scope.UnitId], cancellationToken);
        var unit = found.Count == 0 ? null : found[0];
        if (unit is null)
        {
            return null;
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById(unit.TimeZone);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
    }

    public async Task<IndicatorsResponse> ComputeAsync(
        IndicatorsScope scope,
        string period,
        DateRange current,
        DateRange previous,
        Guid? clinicianUserId,
        Guid? serviceId,
        CancellationToken cancellationToken)
    {
        var permissions = await userAccess.GetPermissionsAsync(cancellationToken);
        var role = permissions.Contains(Permissions.UnitsManage) ? Admin
            : permissions.Contains(Permissions.ClinicalRecordsRead) ? Clinician
            : Secretary;
        return new IndicatorsResponse(
            period,
            role,
            await PeriodAsync(scope, role, current, clinicianUserId, serviceId, cancellationToken),
            await PeriodAsync(scope, role, previous, clinicianUserId, serviceId, cancellationToken));
    }

    private async Task<PeriodIndicators> PeriodAsync(
        IndicatorsScope scope,
        string role,
        DateRange range,
        Guid? clinicianUserId,
        Guid? serviceId,
        CancellationToken cancellationToken)
    {
        var stats = await statistics.GetAsync(
            new AppointmentStatisticsQuery(scope.TenantId, scope.UnitId, range.From, range.To, clinicianUserId, serviceId, role == Clinician ? scope.UserId : null),
            cancellationToken);

        if (role == Admin && await IsBelowAnonymityAsync(scope, range, stats, clinicianUserId, serviceId, cancellationToken))
        {
            return new PeriodIndicators(range.From, range.To, true, null, null, null, null, null, null, null, null, null);
        }

        long? revenueCents = null;
        long? ticket = null;
        if (role != Secretary)
        {
            revenueCents = await revenue.NetPaidCentsAsync(scope.TenantId, stats.CompletedAppointmentIds, cancellationToken);
            ticket = stats.CompletedAppointmentIds.Count == 0 ? null : revenueCents / stats.CompletedAppointmentIds.Count;
        }

        var occupancy = stats.AvailableMinutes == 0 ? 0m : Math.Round(stats.BookedMinutes * 100m / stats.AvailableMinutes, 1);
        return new PeriodIndicators(
            range.From,
            range.To,
            false,
            stats.Scheduled,
            stats.Completed,
            stats.CancelledByPatient,
            stats.CancelledByClinic,
            stats.NoShow,
            occupancy,
            revenueCents,
            ticket,
            stats.NewPatients);
    }

    /// <summary>
    /// The admin view hides a period when the shown group has fewer than k patients, and, when filtered,
    /// also when the rest of the unit has fewer than k patients, so the hidden group cannot be rebuilt by
    /// subtracting the filtered view from the unfiltered one (RN-30).
    /// </summary>
    private async Task<bool> IsBelowAnonymityAsync(
        IndicatorsScope scope,
        DateRange range,
        AppointmentStatistics stats,
        Guid? clinicianUserId,
        Guid? serviceId,
        CancellationToken cancellationToken)
    {
        if (stats.DistinctPatients < MinPatientsForFilteredView)
        {
            return true;
        }

        if (clinicianUserId is null && serviceId is null)
        {
            return false;
        }

        // Every broader view the admin can also open is a parent: unit, and with both filters, each single filter.
        var parents = new List<(Guid? Clinician, Guid? Service)> { (null, null) };
        if (clinicianUserId is not null && serviceId is not null)
        {
            parents.Add((clinicianUserId, null));
            parents.Add((null, serviceId));
        }

        foreach (var (parentClinician, parentService) in parents)
        {
            var parent = await statistics.GetAsync(
                new AppointmentStatisticsQuery(scope.TenantId, scope.UnitId, range.From, range.To, parentClinician, parentService, null),
                cancellationToken);
            var rest = parent.DistinctPatients - stats.DistinctPatients;
            if (rest is > 0 and < MinPatientsForFilteredView)
            {
                return true;
            }
        }

        return false;
    }

    public async Task<IndicatorPreferencesResponse> GetPreferencesAsync(IndicatorsScope scope, CancellationToken cancellationToken)
    {
        var saved = await db.UserPreferences.AsNoTracking().FirstOrDefaultAsync(p => p.TenantId == scope.TenantId && p.UserId == scope.UserId, cancellationToken);
        return saved is null
            ? new IndicatorPreferencesResponse(IndicatorPeriods.Month, null, null, null, null)
            : new IndicatorPreferencesResponse(saved.Period, saved.ClinicianUserId, saved.ServiceId, saved.FromDate, saved.ToDate);
    }

    public async Task SavePreferencesAsync(IndicatorsScope scope, IndicatorPreferencesResponse value, CancellationToken cancellationToken)
    {
        var row = await db.UserPreferences.FirstOrDefaultAsync(p => p.TenantId == scope.TenantId && p.UserId == scope.UserId, cancellationToken);
        if (row is null)
        {
            row = new UserPreference { TenantId = scope.TenantId, UserId = scope.UserId };
            db.UserPreferences.Add(row);
        }

        row.Period = value.Period;
        row.ClinicianUserId = value.ClinicianUserId;
        row.ServiceId = value.ServiceId;
        row.FromDate = value.From;
        row.ToDate = value.To;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }
}
