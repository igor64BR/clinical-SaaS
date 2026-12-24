using Clinical.Audit.Contracts;
using Clinical.Audit.Persistence;

namespace Clinical.Audit;

internal sealed class PlatformAccessRecorder(AuditDbContext context, TimeProvider clock) : IPlatformAccessRecorder
{
    private const int MaxReason = 500;

    public async Task RecordAsync(PlatformAccessEntry entry, CancellationToken cancellationToken)
    {
        context.PlatformAccessEvents.Add(new PlatformAccessEvent
        {
            Id = Guid.CreateVersion7(),
            ActorUserId = entry.ActorUserId,
            Action = entry.Action,
            TargetTenantId = entry.TargetTenantId,
            Reason = entry.Reason is { Length: > MaxReason } ? entry.Reason[..MaxReason] : entry.Reason,
            Method = entry.Method,
            Route = entry.Route,
            TraceId = entry.TraceId,
            Result = entry.Result,
            StatusCode = entry.StatusCode,
            OccurredAt = clock.GetUtcNow(),
        });
        await context.SaveChangesAsync(cancellationToken);
    }
}
