using System.Data.Common;

namespace Clinical.Notifications.Contracts;

/// <summary>One message for the outbox. <paramref name="Payload"/> holds identifiers and plain values, never clinical text.</summary>
public sealed record OutboxMessage(
    string Type,
    Guid? PatientId,
    Guid? UnitId,
    IReadOnlyDictionary<string, string> Payload,
    DateTimeOffset? DeliverAfter = null,
    string? DedupKey = null);

/// <summary>
/// Transactional outbox (RNF-ARQ-03). The producing module passes the transaction that holds its own change,
/// so a rollback also drops the message. The connection must already be bound to the tenant (RLS).
/// </summary>
public interface INotificationOutbox
{
    /// <summary>Adds a pending message. A pending message with the same dedup key is kept and the new one is ignored.</summary>
    Task EnqueueAsync(DbTransaction transaction, Guid tenantId, OutboxMessage message, CancellationToken cancellationToken);

    /// <summary>Discards the pending messages with these dedup keys. Returns how many were discarded.</summary>
    Task<int> DiscardAsync(DbTransaction transaction, IReadOnlyCollection<string> dedupKeys, CancellationToken cancellationToken);
}
