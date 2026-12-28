using Clinical.Organizations.Contracts;
using Clinical.Organizations.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Organizations;

/// <summary>
/// Cross-module read of units. Units are RLS-protected, so each lookup runs in its own scope bound to
/// the requested tenant: the caller never widens its own tenant context.
/// </summary>
internal sealed class UnitDirectory(IServiceScopeFactory scopes, OrganizationsDbContext db) : IUnitDirectory
{
    public async Task<IReadOnlyList<UnitSummary>> FindUnitsAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> unitIds,
        CancellationToken cancellationToken)
    {
        if (unitIds.Count == 0)
        {
            return [];
        }

        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var context = scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>();
        return await context.Units.AsNoTracking()
            .Where(unit => unitIds.Contains(unit.Id))
            .Select(unit => new UnitSummary(unit.Id, unit.TenantId, unit.Name, unit.IsActive, unit.TimeZone, unit.Phone ?? unit.WhatsApp))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UnitSummary>> ListActiveUnitsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var context = scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>();
        return await context.Units.AsNoTracking()
            .Where(unit => unit.IsActive)
            .OrderBy(unit => unit.Name)
            .Select(unit => new UnitSummary(unit.Id, unit.TenantId, unit.Name, unit.IsActive, unit.TimeZone, unit.Phone ?? unit.WhatsApp))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationSummary>> FindOrganizationsAsync(
        IReadOnlyCollection<Guid> tenantIds,
        CancellationToken cancellationToken) =>
        tenantIds.Count == 0
            ? []
            : await db.Tenants.AsNoTracking()
                .Where(tenant => tenantIds.Contains(tenant.Id))
                .OrderBy(tenant => tenant.Name)
                .Select(tenant => new OrganizationSummary(tenant.Id, tenant.Name, tenant.Slug))
                .ToListAsync(cancellationToken);
}
