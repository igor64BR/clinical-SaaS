using Clinical.Scheduling.Contracts;
using Clinical.Scheduling.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Scheduling.Appointments;

/// <summary>Cross-module appointment lookup. Runs in its own scope bound to the requested tenant, so RLS applies.</summary>
internal sealed class AppointmentDirectory(IServiceScopeFactory scopes) : IAppointmentDirectory
{
    private static readonly AppointmentStatus[] NotCounted =
        [AppointmentStatus.CancelledByPatient, AppointmentStatus.CancelledByClinic, AppointmentStatus.Expired];

    public async Task<bool> HasAppointmentInUnitsAsync(
        Guid tenantId,
        Guid patientId,
        IReadOnlyCollection<Guid> unitIds,
        CancellationToken cancellationToken)
    {
        if (unitIds.Count == 0)
        {
            return false;
        }

        await using var scope = Bind(tenantId);
        var db = scope.ServiceProvider.GetRequiredService<SchedulingDbContext>();
        var units = unitIds.ToList();
        return await db.Appointments.AsNoTracking()
            .AnyAsync(a => a.TenantId == tenantId && a.PatientId == patientId && units.Contains(a.UnitId) && !NotCounted.Contains(a.Status), cancellationToken);
    }

    public async Task<bool> IsLiveAppointmentOfPatientAsync(
        Guid tenantId,
        Guid appointmentId,
        Guid patientId,
        Guid unitId,
        CancellationToken cancellationToken)
    {
        await using var scope = Bind(tenantId);
        var db = scope.ServiceProvider.GetRequiredService<SchedulingDbContext>();
        return await db.Appointments.AsNoTracking()
            .AnyAsync(a => a.Id == appointmentId && a.TenantId == tenantId && a.PatientId == patientId && a.UnitId == unitId && !NotCounted.Contains(a.Status), cancellationToken);
    }

    public async Task<AppointmentSummary?> FindAsync(Guid tenantId, Guid appointmentId, CancellationToken cancellationToken)
    {
        await using var scope = Bind(tenantId);
        var db = scope.ServiceProvider.GetRequiredService<SchedulingDbContext>();
        var found = await db.Appointments.AsNoTracking()
            .Where(a => a.Id == appointmentId && a.TenantId == tenantId)
            .FirstOrDefaultAsync(cancellationToken);
        return found is null
            ? null
            : new AppointmentSummary(
                found.Id,
                found.UnitId,
                found.PatientId,
                found.ServiceId,
                found.ServiceName,
                found.Status.ToString(),
                NotCounted.Contains(found.Status),
                found.StartsAt);
    }

    public async Task<IReadOnlySet<Guid>> FilterCancelledByClinicAsync(Guid tenantId, IReadOnlyCollection<Guid> appointmentIds, CancellationToken cancellationToken)
    {
        if (appointmentIds.Count == 0)
        {
            return new HashSet<Guid>();
        }

        await using var scope = Bind(tenantId);
        var db = scope.ServiceProvider.GetRequiredService<SchedulingDbContext>();
        var ids = appointmentIds.ToList();
        var found = await db.Appointments.AsNoTracking()
            .Where(a => a.TenantId == tenantId && ids.Contains(a.Id) && a.Status == AppointmentStatus.CancelledByClinic)
            .Select(a => a.Id)
            .ToListAsync(cancellationToken);
        return found.ToHashSet();
    }

    private AsyncServiceScope Bind(Guid tenantId)
    {
        var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        return scope;
    }
}
