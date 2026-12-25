using System.Data.Common;
using Clinical.Audit.Contracts;
using Clinical.Audit.Persistence;
using Clinical.SharedKernel.Persistence;

namespace Clinical.Audit;

internal sealed class PatientChangeRecorder(AuditDbContext context, TimeProvider clock) : IPatientChangeRecorder
{
    public async Task RecordAsync(PatientChangeEntry entry, CancellationToken cancellationToken)
    {
        Add(entry);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordAsync(PatientChangeEntry entry, DbTransaction transaction, CancellationToken cancellationToken)
    {
        await context.Database.JoinAsync(transaction, cancellationToken);
        try
        {
            Add(entry);
            await context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            await context.Database.LeaveAsync(cancellationToken);
        }
    }

    private void Add(PatientChangeEntry entry) =>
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
}
