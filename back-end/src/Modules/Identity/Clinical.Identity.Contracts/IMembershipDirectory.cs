namespace Clinical.Identity.Contracts;

/// <summary>Read access to unit memberships for other modules (no table access across modules).</summary>
public interface IMembershipDirectory
{
    /// <summary>True when the user holds the role in the unit of the tenant. Other-tenant data is never visible.</summary>
    Task<bool> HasRoleAsync(Guid tenantId, Guid unitId, Guid userId, TeamRole role, CancellationToken cancellationToken);
}
