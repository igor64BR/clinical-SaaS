using Clinical.Identity.Contracts;

namespace Clinical.Identity.Persistence;

/// <summary>
/// User x unit x role. Carries <c>tenant_id</c> and RLS, but is not <c>ITenantOwned</c>: the user reads
/// own rows in every tenant (policy <c>self_memberships</c>), so no tenant query filter applies.
/// </summary>
public sealed class UnitMembership
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    /// <summary>Unit of another module: referenced by id only, no cross-schema foreign key.</summary>
    public Guid UnitId { get; set; }

    public Guid UserId { get; set; }

    public TeamRole Role { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
