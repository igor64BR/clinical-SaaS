namespace Clinical.Identity.Contracts;

/// <summary>Read access to unit memberships for other modules (no table access across modules).</summary>
public interface IMembershipDirectory
{
    /// <summary>True when the user holds the role in the unit of the tenant. Other-tenant data is never visible.</summary>
    Task<bool> HasRoleAsync(Guid tenantId, Guid unitId, Guid userId, TeamRole role, CancellationToken cancellationToken);

    /// <summary>Members holding the role in the unit of the tenant, with display name, ordered by name.</summary>
    Task<IReadOnlyList<UnitMember>> ListByRoleAsync(Guid tenantId, Guid unitId, TeamRole role, CancellationToken cancellationToken);
}

/// <summary>Non-clinical identification of a team member (id and display name only).</summary>
public sealed record UnitMember(Guid UserId, string FullName);
