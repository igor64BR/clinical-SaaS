using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Identity.Authorization;

/// <summary>Cross-module membership lookup. Runs in its own scope bound to the requested tenant, so RLS applies.</summary>
internal sealed class MembershipDirectory(IServiceScopeFactory scopes) : IMembershipDirectory
{
    public async Task<bool> HasRoleAsync(Guid tenantId, Guid unitId, Guid userId, TeamRole role, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        return await db.UnitMemberships.AsNoTracking()
            .AnyAsync(m => m.TenantId == tenantId && m.UnitId == unitId && m.UserId == userId && m.Role == role, cancellationToken);
    }
}
