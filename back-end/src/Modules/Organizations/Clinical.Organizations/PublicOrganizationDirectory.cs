using Clinical.Organizations.Contracts;
using Clinical.Organizations.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Organizations;

/// <summary>
/// Tenants are global; units are RLS-protected, so they are read in a scope bound to the tenant of the slug.
/// Only the public projection leaves this class.
/// </summary>
internal sealed class PublicOrganizationDirectory(IServiceScopeFactory scopes) : IPublicOrganizationDirectory
{
    public async Task<PublicOrganization?> FindBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<TenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>();
        var normalized = slug.Trim().ToLowerInvariant();
        var tenant = await db.Tenants.AsNoTracking()
            .Where(entity => entity.Slug == normalized && entity.Status == TenantStatus.Active)
            .Select(entity => new { entity.Id, entity.Name, entity.Slug })
            .FirstOrDefaultAsync(cancellationToken);
        if (tenant is null)
        {
            return null;
        }

        tenantContext.TenantId = tenant.Id;
        var units = await db.Units.AsNoTracking()
            .Where(unit => unit.IsActive)
            .OrderBy(unit => unit.Name)
            .ThenBy(unit => unit.Id)
            .Select(unit => new PublicUnit(
                unit.Id,
                unit.Name,
                unit.Street,
                unit.Number,
                unit.Complement,
                unit.District,
                unit.City,
                unit.State,
                unit.Cep,
                unit.Phone,
                unit.WhatsApp))
            .ToListAsync(cancellationToken);
        return new PublicOrganization(tenant.Id, tenant.Name, tenant.Slug, units);
    }
}
