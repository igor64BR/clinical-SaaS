using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Identity.Authorization;

/// <summary>Runs in its own scope bound to the requested tenant, so RLS applies.</summary>
internal sealed class ProfessionalRegistryGate(IServiceScopeFactory scopes) : IProfessionalRegistryGate
{
    public async Task<bool> IsActiveAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        return await db.ProfessionalRegistries.AsNoTracking()
            .AnyAsync(r => r.TenantId == tenantId && r.UserId == userId && r.Status == RegistryStatus.Active, cancellationToken);
    }
}
