using Clinical.Audit.Contracts;
using Clinical.Audit.Persistence;

namespace Clinical.Audit;

internal sealed class PatientChangeRecorder(AuditDbContext context, TimeProvider clock) : IPatientChangeRecorder
{
    public async Task RecordAsync(PatientChangeEntry entry, CancellationToken cancellationToken)
    {
        context.PatientChangedEvents.Add(new PatientChangedEvent
        {
            Id = Guid.NewGuid(),
            TenantId = entry.TenantId,
            UserId = entry.UserId,
            UnitId = entry.UnitId,
            PatientId = entry.PatientId,
            Action = entry.Action,
            ChangedFields = string.Join(',', entry.ChangedFields),
            OccurredAt = clock.GetUtcNow(),
        });
        await context.SaveChangesAsync(cancellationToken);
    }
}
