namespace Clinical.Organizations;

public static class TenantStatus
{
    public const string Active = "active";

    public const string Suspended = "suspended";
}

/// <summary>Clinic organization. Global record: no <c>tenant_id</c>, no RLS.</summary>
public sealed class Tenant
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string LegalName { get; set; } = string.Empty;

    /// <summary>14 digits, unique. Null only on rows that predate the platform admin change.</summary>
    public string? Cnpj { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Status { get; set; } = TenantStatus.Active;

    public DateTimeOffset? SuspendedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Single-use invite (72 h) for the first admin of an organization. Only the token hash is stored.</summary>
public sealed class AdminInvitation : Clinical.SharedKernel.Persistence.ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Email { get; set; } = string.Empty;

    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? UsedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
