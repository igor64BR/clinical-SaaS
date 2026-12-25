namespace Clinical.Identity.Contracts;

/// <summary>
/// Link between an account and a patient record, implemented by the patient module. Feeds the <c>privacy.self</c>
/// policy and the choice of organization at sign in for accounts without a team membership.
/// </summary>
public interface IPatientAccountLinks
{
    /// <summary>True when the account is linked to a patient of the tenant (the tenant of the current scope).</summary>
    Task<bool> IsLinkedAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Tenants where the account is linked to a patient. Needs the user in the scope tenant context (self read policy).</summary>
    Task<IReadOnlyList<Guid>> FindTenantIdsAsync(Guid userId, CancellationToken cancellationToken);
}
