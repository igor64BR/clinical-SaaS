using Clinical.Audit.Contracts;
using Clinical.Audit.Persistence;

namespace Clinical.Audit;

internal sealed class ClinicalAccessRecorder(AuditDbContext context, TimeProvider clock) : IClinicalAccessRecorder
{
    public async Task RecordAsync(ClinicalAccessEntry entry, CancellationToken cancellationToken)
    {
        context.ClinicalAccessEvents.Add(new ClinicalAccessEvent
        {
            Id = Guid.NewGuid(),
            TenantId = entry.TenantId,
            UserId = entry.UserId,
            UnitId = entry.UnitId,
            PatientId = entry.PatientId,
            Resource = entry.Resource,
            Action = entry.Action,
            OccurredAt = clock.GetUtcNow(),
        });
        await context.SaveChangesAsync(cancellationToken);
    }
}
