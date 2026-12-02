using Clinical.Audit.Contracts;
using Clinical.Audit.Persistence;

namespace Clinical.Audit;

internal sealed class AccessDeniedRecorder(AuditDbContext context) : IAccessDeniedRecorder
{
    public async Task RecordAsync(AccessDeniedEntry entry, CancellationToken cancellationToken)
    {
        context.AccessDeniedEvents.Add(new AccessDeniedEvent
        {
            Id = Guid.NewGuid(),
            TenantId = entry.TenantId,
            UserId = entry.UserId,
            UnitId = entry.UnitId,
            Permission = entry.Permission,
            Method = entry.Method,
            Route = entry.Route,
            TraceId = entry.TraceId,
            OccurredAt = DateTimeOffset.UtcNow,
        });
        await context.SaveChangesAsync(cancellationToken);
    }
}
