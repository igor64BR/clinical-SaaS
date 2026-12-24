using System.Data.Common;
using System.Text.Json;
using Clinical.Notifications.Contracts;
using Npgsql;
using NpgsqlTypes;

namespace Clinical.Notifications;

/// <summary>
/// Writes on the transaction of the producing module (same connection, so same tenant binding and same commit).
/// Raw SQL on purpose: the producer owns the transaction, this module only adds a row to it.
/// </summary>
internal sealed class SqlNotificationOutbox(TimeProvider clock) : INotificationOutbox
{
    private const string InsertSql = """
        INSERT INTO notifications.outbox_messages
            (id, tenant_id, type, patient_id, unit_id, payload, dedup_key, deliver_after, next_attempt_at, status, attempts, created_at)
        VALUES (@id, @tenant_id, @type, @patient_id, @unit_id, @payload, @dedup_key, @deliver_after, @deliver_after, 'pending', 0, @now)
        ON CONFLICT (tenant_id, dedup_key) WHERE status = 'pending' DO NOTHING
        """;

    private const string DiscardSql = """
        UPDATE notifications.outbox_messages
        SET status = 'discarded', processed_at = @now
        WHERE status = 'pending' AND dedup_key = ANY(@keys)
        """;

    public async Task EnqueueAsync(DbTransaction transaction, Guid tenantId, OutboxMessage message, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await using var command = CreateCommand(transaction, InsertSql);
        command.Parameters.AddWithValue("id", Guid.CreateVersion7());
        command.Parameters.AddWithValue("tenant_id", tenantId);
        command.Parameters.AddWithValue("type", message.Type);
        command.Parameters.AddWithValue("patient_id", (object?)message.PatientId ?? DBNull.Value);
        command.Parameters.AddWithValue("unit_id", (object?)message.UnitId ?? DBNull.Value);
        command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = JsonSerializer.Serialize(message.Payload) });
        command.Parameters.AddWithValue("dedup_key", (object?)message.DedupKey ?? DBNull.Value);
        command.Parameters.AddWithValue("deliver_after", message.DeliverAfter ?? now);
        command.Parameters.AddWithValue("now", now);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> DiscardAsync(DbTransaction transaction, IReadOnlyCollection<string> dedupKeys, CancellationToken cancellationToken)
    {
        if (dedupKeys.Count == 0)
        {
            return 0;
        }

        await using var command = CreateCommand(transaction, DiscardSql);
        command.Parameters.AddWithValue("keys", dedupKeys.ToArray());
        command.Parameters.AddWithValue("now", clock.GetUtcNow());
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static NpgsqlCommand CreateCommand(DbTransaction transaction, string sql) =>
        transaction is NpgsqlTransaction { Connection: { } connection } npgsql
            ? new NpgsqlCommand(sql, connection, npgsql)
            : throw new InvalidOperationException("The outbox needs a Npgsql transaction.");
}
