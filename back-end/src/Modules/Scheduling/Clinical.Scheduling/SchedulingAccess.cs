using Clinical.Identity.Contracts;
using Clinical.Organizations.Contracts;
using Clinical.Patients.Contracts;

namespace Clinical.Scheduling;

/// <summary>Active unit of the caller with its time zone.</summary>
internal sealed record ActiveUnit(Guid TenantId, Guid UnitId, Guid UserId, TimeZoneInfo Zone);

/// <summary>
/// Who may touch which agenda. Every route works on the active unit of the token only: permissions were
/// granted for that unit, so another unit (even of the same org) answers as not found.
/// </summary>
internal sealed class SchedulingAccess(ICurrentUser currentUser, IUserAccess userAccess, IUnitDirectory units, IPatientDirectory patients, IMembershipDirectory memberships)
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

    /// <summary>
    /// Unit policy routes: the active unit, or any other active unit of the tenant where the caller is admin
    /// (the route itself already demands the units permission in the active unit).
    /// </summary>
    public async Task<ActiveUnit?> ResolveAdministeredUnitAsync(Guid unitId, CancellationToken cancellationToken)
    {
        if (currentUser is not { UserId: { } userId, TenantId: { } tenantId })
        {
            return null;
        }

        if (currentUser.UnitId != unitId
            && !(await memberships.HasRoleAsync(tenantId, unitId, userId, TeamRole.Admin, cancellationToken)))
        {
            return null;
        }

        var found = await units.FindUnitsAsync(tenantId, [unitId], cancellationToken);
        return found.Count == 0 || !found[0].IsActive ? null : new ActiveUnit(tenantId, unitId, userId, ZoneOf(found[0].TimeZone));
    }

    /// <summary>
    /// Patient routes: the tenant comes from the token, the unit from the request (a patient token has no active unit).
    /// Null when the unit is not an active unit of the tenant.
    /// </summary>
    public async Task<ActiveUnit?> ResolveUnitOfTenantAsync(Guid unitId, CancellationToken cancellationToken)
    {
        if (currentUser is not { UserId: { } userId, TenantId: { } tenantId })
        {
            return null;
        }

        var found = await units.FindUnitsAsync(tenantId, [unitId], cancellationToken);
        return found.Count == 0 || !found[0].IsActive ? null : new ActiveUnit(tenantId, unitId, userId, ZoneOf(found[0].TimeZone));
    }

    /// <summary>Patient record linked to the caller in the token tenant, or null.</summary>
    public async Task<Guid?> ResolveOwnPatientAsync(CancellationToken cancellationToken)
    {
        if (currentUser is not { UserId: { } userId, TenantId: { } tenantId })
        {
            return null;
        }

        return (await patients.FindByUserAsync(tenantId, userId, cancellationToken))?.Id;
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
