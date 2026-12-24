using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Identity.Authorization;

/// <summary>Reads memberships for the token user. Memoized for one request only; never across requests.</summary>
internal sealed class UserAccess(IHttpContextAccessor httpContextAccessor, IdentityDbContext db) : IUserAccess
{
    private IReadOnlySet<string>? _permissions;

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(CancellationToken cancellationToken)
    {
        if (_permissions is not null)
        {
            return _permissions;
        }

        var user = httpContextAccessor.HttpContext?.User;
        var (userId, tenantId, unitId) = (user?.UserId(), user?.TenantId(), user?.UnitId());
        if (userId is null)
        {
            return _permissions = new HashSet<string>();
        }

        // Platform permissions come from the global flag, read from the database on every request. Never from the token.
        var isPlatformAdmin = await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.IsPlatformAdmin, cancellationToken);
        var platform = isPlatformAdmin ? Permissions.Platform : [];
        if (tenantId is null || unitId is null)
        {
            return _permissions = platform.ToHashSet(StringComparer.Ordinal);
        }

        var roles = await db.UnitMemberships
            .AsNoTracking()
            .Where(m => m.UserId == userId && m.TenantId == tenantId && m.UnitId == unitId)
            .Select(m => m.Role)
            .ToListAsync(cancellationToken);
        return _permissions = RolePermissionMap.For(roles).Concat(platform).ToHashSet(StringComparer.Ordinal);
    }

    public async Task<IReadOnlyCollection<Guid>> GetAccessibleUnitIdsAsync(CancellationToken cancellationToken)
    {
        var user = httpContextAccessor.HttpContext?.User;
        var (userId, tenantId) = (user?.UserId(), user?.TenantId());
        if (userId is null || tenantId is null)
        {
            return [];
        }

        return await db.UnitMemberships
            .AsNoTracking()
            .Where(m => m.UserId == userId && m.TenantId == tenantId)
            .Select(m => m.UnitId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
