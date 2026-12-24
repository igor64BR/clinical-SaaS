using Clinical.SharedKernel.Persistence;

namespace Clinical.Notifications;

public static class OutboxStatus
{
    public const string Pending = "pending";

    public const string Sent = "sent";

    public const string Dead = "dead";

    public const string Discarded = "discarded";
}

/// <summary>One queued notification. Payload holds identifiers and plain values only.</summary>
public sealed class OutboxEntry : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Type { get; set; } = string.Empty;

    public Guid? PatientId { get; set; }

    public Guid? UnitId { get; set; }

    public string Payload { get; set; } = "{}";

    public string? DedupKey { get; set; }

    public DateTimeOffset DeliverAfter { get; set; }

    public DateTimeOffset NextAttemptAt { get; set; }

    public string Status { get; set; } = OutboxStatus.Pending;

    public int Attempts { get; set; }

    /// <summary>Exception type only. Never a message: it could carry an address.</summary>
    public string? LastError { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ProcessedAt { get; set; }
}

/// <summary>In-app history of one account.</summary>
public sealed class UserNotification : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid UserId { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ReadAt { get; set; }

    public Guid? OutboxId { get; set; }
}
