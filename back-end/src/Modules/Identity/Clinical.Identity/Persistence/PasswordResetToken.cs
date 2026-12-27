namespace Clinical.Identity.Persistence;

/// <summary>
/// Single-use password reset token (30 min). Only the SHA-256 hash is stored. Global user data like <see cref="AppUser"/>:
/// no <c>tenant_id</c> and no RLS, because the account belongs to no organization.
/// </summary>
public sealed class PasswordResetToken
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? UsedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
