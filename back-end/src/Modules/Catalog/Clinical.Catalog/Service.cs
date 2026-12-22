using Clinical.SharedKernel.Persistence;

namespace Clinical.Catalog;

/// <summary>Schedulable service of one organization.</summary>
public sealed class Service : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Trimmed, lower-case name. Backs the per-organization uniqueness.</summary>
    public string NameKey { get; set; } = string.Empty;

    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
}

/// <summary>A clinician enabled to perform a service in one unit.</summary>
public sealed class ServiceClinician : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid ServiceId { get; set; }

    public Guid UnitId { get; set; }

    public Guid ClinicianUserId { get; set; }
}
