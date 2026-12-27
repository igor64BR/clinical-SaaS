using Clinical.Catalog.Contracts;
using Clinical.Catalog.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Catalog.Services;

/// <summary>
/// Cross-module read of the catalog. Tables are RLS-protected, so each lookup runs in its own scope bound
/// to the requested tenant: the caller never widens its own tenant context.
/// </summary>
internal sealed class CatalogDirectory(IServiceScopeFactory scopes) : ICatalogDirectory
{
    public async Task<ServiceSummary?> FindActiveServiceAsync(Guid tenantId, Guid serviceId, CancellationToken cancellationToken)
    {
        await using var scope = OpenScope(tenantId, out var db);
        return await db.Services.AsNoTracking()
            .Where(service => service.Id == serviceId && service.IsActive)
            .Select(service => new ServiceSummary(service.Id, service.Name, service.DurationMinutes, service.Price))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ServiceSummary>> ListActiveServicesAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        await using var scope = OpenScope(tenantId, out var db);
        return await db.Services.AsNoTracking()
            .Where(service => service.IsActive)
            .OrderBy(service => service.Name)
            .ThenBy(service => service.Id)
            .Select(service => new ServiceSummary(service.Id, service.Name, service.DurationMinutes, service.Price))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetEnabledClinicianIdsAsync(
        Guid tenantId,
        Guid serviceId,
        Guid unitId,
        CancellationToken cancellationToken)
    {
        await using var scope = OpenScope(tenantId, out var db);
        return await EnabledQuery(db, serviceId, unitId)
            .Select(link => link.ClinicianUserId)
            .OrderBy(id => id)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsClinicianEnabledAsync(
        Guid tenantId,
        Guid serviceId,
        Guid unitId,
        Guid clinicianUserId,
        CancellationToken cancellationToken)
    {
        await using var scope = OpenScope(tenantId, out var db);
        return await EnabledQuery(db, serviceId, unitId).AnyAsync(link => link.ClinicianUserId == clinicianUserId, cancellationToken);
    }

    public async Task<IReadOnlyList<BookableService>> ListBookableAsync(Guid tenantId, Guid unitId, CancellationToken cancellationToken)
    {
        await using var scope = OpenScope(tenantId, out var db);
        var links = await db.ServiceClinicians.AsNoTracking()
            .Where(link => link.UnitId == unitId)
            .Select(link => new { link.ServiceId, link.ClinicianUserId })
            .ToListAsync(cancellationToken);
        var serviceIds = links.Select(link => link.ServiceId).Distinct().ToList();
        var services = await db.Services.AsNoTracking()
            .Where(service => service.IsActive && serviceIds.Contains(service.Id))
            .OrderBy(service => service.Name)
            .ToListAsync(cancellationToken);
        return services
            .Select(service => new BookableService(
                new ServiceSummary(service.Id, service.Name, service.DurationMinutes, service.Price),
                links.Where(link => link.ServiceId == service.Id).Select(link => link.ClinicianUserId).Order().ToList()))
            .ToList();
    }

    private static IQueryable<ServiceClinician> EnabledQuery(CatalogDbContext db, Guid serviceId, Guid unitId) =>
        db.ServiceClinicians.AsNoTracking()
            .Where(link => link.ServiceId == serviceId && link.UnitId == unitId)
            .Where(link => db.Services.Any(service => service.Id == link.ServiceId && service.IsActive));

    private AsyncServiceScope OpenScope(Guid tenantId, out CatalogDbContext db)
    {
        var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        return scope;
    }
}
