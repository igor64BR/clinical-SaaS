namespace Clinical.Organizations.Contracts;

public sealed record UnitSummary(Guid Id, Guid TenantId, string Name, bool IsActive);

public sealed record OrganizationSummary(Guid Id, string Name);

/// <summary>Read access to organizations and units for other modules (no table access across modules).</summary>
public interface IUnitDirectory
{
    /// <summary>Units of one tenant by id. Ids of other tenants or unknown ids are simply absent.</summary>
    Task<IReadOnlyList<UnitSummary>> FindUnitsAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> unitIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<OrganizationSummary>> FindOrganizationsAsync(
        IReadOnlyCollection<Guid> tenantIds,
        CancellationToken cancellationToken);
}
