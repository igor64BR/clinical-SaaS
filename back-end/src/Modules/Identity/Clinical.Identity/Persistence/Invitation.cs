using Clinical.Identity.Contracts;
using Clinical.SharedKernel.Persistence;

namespace Clinical.Identity.Persistence;

public static class InvitationStatus
{
    public const string Pending = "pending";

    public const string Accepted = "accepted";

    public const string Revoked = "revoked";

    /// <summary>Never stored: a pending invitation past <c>expires_at</c> is shown as expired.</summary>
    public const string Expired = "expired";
}

/// <summary>Team invitation (7 days) to one unit with one role. Only the token hash is stored.</summary>
public sealed class Invitation : ITenantOwned
{
    public const int ValidDays = 7;

    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    /// <summary>Unit of another module: referenced by id only.</summary>
    public Guid UnitId { get; set; }

    /// <summary>Lower-cased address of the invited person.</summary>
    public string Email { get; set; } = string.Empty;

    public TeamRole Role { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public string Status { get; set; } = InvitationStatus.Pending;

    public DateTimeOffset ExpiresAt { get; set; }

    public Guid InvitedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? AcceptedAt { get; set; }

    public Guid? AcceptedBy { get; set; }

    public string StatusAt(DateTimeOffset now) =>
        Status == InvitationStatus.Pending && ExpiresAt <= now ? InvitationStatus.Expired : Status;
}
