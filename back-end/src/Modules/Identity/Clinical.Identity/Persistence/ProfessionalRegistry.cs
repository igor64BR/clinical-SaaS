using Clinical.SharedKernel.Persistence;

namespace Clinical.Identity.Persistence;

public static class RegistryStatus
{
    public const string Pending = "pending";

    public const string Active = "active";

    public const string Inactive = "inactive";
}

/// <summary>RF-IAM-14: council registry (CRO/UF) of a clinician. One row per user per organization; admin validates it.</summary>
public sealed class ProfessionalRegistry : ITenantOwned
{
    public const string DefaultCouncil = "CRO";

    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid UserId { get; set; }

    public string Council { get; set; } = DefaultCouncil;

    public string Number { get; set; } = string.Empty;

    /// <summary>Two upper-case letters.</summary>
    public string Uf { get; set; } = string.Empty;

    public string Status { get; set; } = RegistryStatus.Pending;

    public Guid? ValidatedBy { get; set; }

    public DateTimeOffset? ValidatedAt { get; set; }

    public Guid? InactivatedBy { get; set; }

    public DateTimeOffset? InactivatedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
