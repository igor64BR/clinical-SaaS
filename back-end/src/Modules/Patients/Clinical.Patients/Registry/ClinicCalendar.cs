using Clinical.Identity.Contracts;
using Clinical.Organizations.Contracts;

namespace Clinical.Patients.Registry;

/// <summary>Today's date in the time zone of the active unit. Defines who is a minor (RN-37).</summary>
internal sealed class ClinicCalendar(ICurrentUser currentUser, IUnitDirectory units, TimeProvider clock)
{
    private const string DefaultZone = "America/Sao_Paulo";

    public async Task<DateOnly> TodayAsync(CancellationToken cancellationToken)
    {
        var zone = DefaultZone;
        if (currentUser is { TenantId: { } tenantId, UnitId: { } unitId })
        {
            var found = await units.FindUnitsAsync(tenantId, [unitId], cancellationToken);
            var unit = found.Count > 0 ? found[0] : null;
            zone = unit?.TimeZone ?? DefaultZone;
        }

        var info = TimeZoneInfo.FindSystemTimeZoneById(zone);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), info).DateTime);
    }
}
