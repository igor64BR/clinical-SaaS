using Clinical.SharedKernel.Persistence;

namespace Clinical.Organizations;

/// <summary>Clinic unit (branch) of a tenant.</summary>
public sealed class Unit : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public string Cep { get; set; } = string.Empty;

    public string Street { get; set; } = string.Empty;

    public string Number { get; set; } = string.Empty;

    public string? Complement { get; set; }

    public string District { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public string? Phone { get; set; }

    public string? WhatsApp { get; set; }

    /// <summary>IANA time zone id, e.g. <c>America/Sao_Paulo</c>.</summary>
    public string TimeZone { get; set; } = "America/Sao_Paulo";

    /// <summary>Specialty module code. <c>dentistry</c> in the MVP.</summary>
    public string Specialty { get; set; } = "dentistry";

    public DateTimeOffset CreatedAt { get; set; }
}
