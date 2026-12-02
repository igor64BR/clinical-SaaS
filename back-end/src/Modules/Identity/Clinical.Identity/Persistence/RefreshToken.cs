namespace Clinical.Identity.Persistence;

/// <summary>Opaque refresh token, stored only as SHA-256 hash. One <see cref="FamilyId"/> per session.</summary>
public sealed class RefreshToken
{
    public Guid Id { get; set; }

    public Guid FamilyId { get; set; }

    public Guid UserId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    /// <summary>Organization and unit active in the session, reissued on refresh.</summary>
    public Guid? TenantId { get; set; }

    public Guid? UnitId { get; set; }

    /// <summary>Sliding expiry (14 days), never beyond <see cref="FamilyExpiresAt"/>.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Absolute limit of the session (30 days from login).</summary>
    public DateTimeOffset FamilyExpiresAt { get; set; }

    public DateTimeOffset? UsedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
