using System.Data.Common;
using Clinical.Audit.Contracts;
using Clinical.Audit.Persistence;
using Npgsql;

namespace Clinical.Audit;

internal sealed class PlatformAccessRecorder(AuditDbContext context, TimeProvider clock) : IPlatformAccessRecorder
{
    private const int MaxReason = 500;

    // Raw SQL on purpose: the producing module owns the transaction, this module only adds a row to it.
    private const string InsertSql = """
        INSERT INTO audit.platform_access_events
            (id, actor_user_id, action, target_tenant_id, reason, method, route, trace_id, result, status_code, occurred_at)
        VALUES (@id, @actor, @action, @target, @reason, @method, @route, @trace, @result, @status, @now)
        """;

    public async Task RecordAsync(PlatformAccessEntry entry, CancellationToken cancellationToken)
    {
        context.PlatformAccessEvents.Add(new PlatformAccessEvent
        {
            Id = Guid.CreateVersion7(),
            ActorUserId = entry.ActorUserId,
            Action = entry.Action,
            TargetTenantId = entry.TargetTenantId,
            Reason = Truncate(entry.Reason),
            Method = entry.Method,
            Route = entry.Route,
            TraceId = entry.TraceId,
            Result = entry.Result,
            StatusCode = entry.StatusCode,
            OccurredAt = clock.GetUtcNow(),
        });
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordAsync(DbTransaction transaction, PlatformAccessEntry entry, CancellationToken cancellationToken)
    {
        if (transaction is not NpgsqlTransaction { Connection: { } connection } npgsql)
        {
            throw new InvalidOperationException("The platform audit needs a Npgsql transaction.");
        }

        await using var command = new NpgsqlCommand(InsertSql, connection, npgsql);
        command.Parameters.AddWithValue("id", Guid.CreateVersion7());
        command.Parameters.AddWithValue("actor", (object?)entry.ActorUserId ?? DBNull.Value);
        command.Parameters.AddWithValue("action", entry.Action);
        command.Parameters.AddWithValue("target", (object?)entry.TargetTenantId ?? DBNull.Value);
        command.Parameters.AddWithValue("reason", (object?)Truncate(entry.Reason) ?? DBNull.Value);
        command.Parameters.AddWithValue("method", entry.Method);
        command.Parameters.AddWithValue("route", entry.Route);
        command.Parameters.AddWithValue("trace", (object?)entry.TraceId ?? DBNull.Value);
        command.Parameters.AddWithValue("result", entry.Result);
        command.Parameters.AddWithValue("status", entry.StatusCode);
        command.Parameters.AddWithValue("now", clock.GetUtcNow());
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static string? Truncate(string? reason) => reason is { Length: > MaxReason } ? reason[..MaxReason] : reason;
}
