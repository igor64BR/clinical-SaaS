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

    public async Task<IReadOnlyList<UnitMember>> ListByRoleAsync(Guid tenantId, Guid unitId, TeamRole role, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        return await db.UnitMemberships.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.UnitId == unitId && m.Role == role)
            .Join(db.Users, m => m.UserId, u => u.Id, (m, u) => new { u.Id, u.FullName })
            .Distinct()
            .OrderBy(x => x.FullName).ThenBy(x => x.Id)
            .Select(x => new UnitMember(x.Id, x.FullName))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UnitRole>> FindRolesAsync(Guid tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var rows = await db.UnitMemberships.AsNoTracking()
            .Where(m => m.TenantId == tenantId && userIds.Contains(m.UserId))
            .Select(m => new UnitRole(m.UserId, m.UnitId, m.Role))
            .ToListAsync(cancellationToken);
        return rows;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> FindNamesAsync(Guid tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var rows = await db.UnitMemberships.AsNoTracking()
            .Where(m => m.TenantId == tenantId && userIds.Contains(m.UserId))
            .Join(db.Users, m => m.UserId, u => u.Id, (m, u) => new { u.Id, u.FullName })
            .Distinct()
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(row => row.Id, row => row.FullName);
    }
}
