namespace Clinical.Catalog.Contracts;

/// <summary>Schedulable service as other modules see it.</summary>
public sealed record ServiceSummary(Guid Id, string Name, int DurationMinutes, decimal Price);

/// <summary>Active service with the clinicians enabled for it in one unit.</summary>
public sealed record BookableService(ServiceSummary Service, IReadOnlyList<Guid> ClinicianIds);

/// <summary>Read access to the service catalog for other modules (no table access across modules).</summary>
public interface ICatalogDirectory
{
    /// <summary>Active service of one tenant. Inactive, unknown or other-tenant ids come back as null.</summary>
    Task<ServiceSummary?> FindActiveServiceAsync(Guid tenantId, Guid serviceId, CancellationToken cancellationToken);

    /// <summary>Clinicians enabled for an active service in one unit. Empty when the service is inactive or unknown.</summary>
    Task<IReadOnlyList<Guid>> GetEnabledClinicianIdsAsync(
        Guid tenantId,
        Guid serviceId,
        Guid unitId,
        CancellationToken cancellationToken);

    /// <summary>True only when the service is active and the clinician is enabled for it in the unit.</summary>
    Task<bool> IsClinicianEnabledAsync(
        Guid tenantId,
        Guid serviceId,
        Guid unitId,
        Guid clinicianUserId,
        CancellationToken cancellationToken);

    /// <summary>Active services of one tenant, ordered by name.</summary>
    Task<IReadOnlyList<ServiceSummary>> ListActiveServicesAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>Active services that have at least one clinician enabled in the unit, with those clinicians, ordered by service name.</summary>
    Task<IReadOnlyList<BookableService>> ListBookableAsync(Guid tenantId, Guid unitId, CancellationToken cancellationToken);
}
