namespace Clinical.Organizations.Contracts;

public sealed record UnitSummary(Guid Id, Guid TenantId, string Name, bool IsActive, string TimeZone = "America/Sao_Paulo", string? Phone = null);

public sealed record OrganizationSummary(Guid Id, string Name, string Slug);

/// <summary>Read access to organizations and units for other modules (no table access across modules).</summary>
public interface IUnitDirectory
{
    /// <summary>Units of one tenant by id. Ids of other tenants or unknown ids are simply absent.</summary>
    Task<IReadOnlyList<UnitSummary>> FindUnitsAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> unitIds,
        CancellationToken cancellationToken);

    /// <summary>Active units of one tenant, ordered by name.</summary>
    Task<IReadOnlyList<UnitSummary>> ListActiveUnitsAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrganizationSummary>> FindOrganizationsAsync(
        IReadOnlyCollection<Guid> tenantIds,
        CancellationToken cancellationToken);
}
