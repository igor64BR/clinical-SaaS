using Clinical.Organizations.Contracts;
using Clinical.Organizations.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Organizations.Platform;

internal sealed class OrganizationStatus(OrganizationsDbContext db) : IOrganizationStatus
{
    public Task<bool> IsSuspendedAsync(Guid tenantId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().AnyAsync(tenant => tenant.Id == tenantId && tenant.Status == TenantStatus.Suspended, cancellationToken);

    public async Task<IReadOnlySet<Guid>> FindSuspendedAsync(IReadOnlyCollection<Guid> tenantIds, CancellationToken cancellationToken) =>
        tenantIds.Count == 0
            ? new HashSet<Guid>()
            : (await db.Tenants.AsNoTracking()
                .Where(tenant => tenantIds.Contains(tenant.Id) && tenant.Status == TenantStatus.Suspended)
                .Select(tenant => tenant.Id)
                .ToListAsync(cancellationToken)).ToHashSet();
}
