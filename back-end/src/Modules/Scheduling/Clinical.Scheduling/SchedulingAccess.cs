using Clinical.Identity.Contracts;
using Clinical.Organizations.Contracts;

namespace Clinical.Scheduling;

/// <summary>Active unit of the caller with its time zone.</summary>
internal sealed record ActiveUnit(Guid TenantId, Guid UnitId, Guid UserId, TimeZoneInfo Zone);

/// <summary>
/// Who may touch which agenda. Every route works on the active unit of the token only: permissions were
/// granted for that unit, so another unit (even of the same org) answers as not found.
/// </summary>
internal sealed class SchedulingAccess(ICurrentUser currentUser, IUserAccess userAccess, IUnitDirectory units)
{
    private const string DefaultZone = "America/Sao_Paulo";

    public async Task<ActiveUnit?> ResolveUnitAsync(Guid unitId, CancellationToken cancellationToken)
    {
        if (currentUser is not { UserId: { } userId, TenantId: { } tenantId, UnitId: { } active } || active != unitId)
        {
            return null;
        }

        var found = await units.FindUnitsAsync(tenantId, [unitId], cancellationToken);
        if (found.Count == 0 || !found[0].IsActive)
        {
            return null;
        }

        return new ActiveUnit(tenantId, unitId, userId, ZoneOf(found[0].TimeZone));
    }

    /// <summary>Appointments: the own agenda needs write; any other clinician needs write-unit.</summary>
    public async Task<bool> CanWriteAgendaOfAsync(ActiveUnit unit, Guid clinicianId, CancellationToken cancellationToken)
    {
        var permissions = await userAccess.GetPermissionsAsync(cancellationToken);
        return permissions.Contains(Permissions.SchedulingWrite)
            && (permissions.Contains(Permissions.SchedulingWriteUnit) || clinicianId == unit.UserId);
    }

    /// <summary>Working hours and exceptions: admin edits any; a clinician edits the own. A unit-wide change (no clinician) is admin only.</summary>
    public async Task<bool> CanEditHoursOfAsync(ActiveUnit unit, Guid? clinicianId, CancellationToken cancellationToken)
    {
        var permissions = await userAccess.GetPermissionsAsync(cancellationToken);
        return permissions.Contains(Permissions.SchedulingManageHours)
            || (clinicianId is { } id && id == unit.UserId && permissions.Contains(Permissions.SchedulingWrite));
    }

    private static TimeZoneInfo ZoneOf(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(DefaultZone);
        }
    }
}
