using Microsoft.AspNetCore.Identity;

namespace Clinical.Identity.Persistence;

/// <summary>Global account (no <c>tenant_id</c>). Team roles live in <see cref="UnitMembership"/>.</summary>
public sealed class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>Super admin flag (global to the account).</summary>
    public bool IsPlatformAdmin { get; set; }

    /// <summary>Instant of the last wrong password. Failures older than the window are forgotten.</summary>
    public DateTimeOffset? LastFailedAccessAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
