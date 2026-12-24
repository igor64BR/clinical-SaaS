namespace Clinical.Organizations.Contracts;

/// <summary>Suspension state of organizations, for modules that must deny access to a suspended tenant.</summary>
public interface IOrganizationStatus
{
    Task<bool> IsSuspendedAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>Which of the given organizations are suspended.</summary>
    Task<IReadOnlySet<Guid>> FindSuspendedAsync(IReadOnlyCollection<Guid> tenantIds, CancellationToken cancellationToken);
}
