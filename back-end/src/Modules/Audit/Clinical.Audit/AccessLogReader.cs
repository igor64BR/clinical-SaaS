using Clinical.Audit.Contracts;
using Clinical.Audit.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Audit;

internal sealed class AccessLogReader(AuditDbContext db) : IAccessLogReader
{
    public const string Clinical = "clinical";
    public const string Registry = "registry";
    private const string RegistryResource = "patient-registry";
    private const string DeniedAction = "denied";

    // Views of the log itself are kept in the trail but not listed back: every page view would push the real accesses away.
    private const string ViewedAction = "access_log_viewed";

    public async Task<AccessLogRows> ListAsync(Guid patientId, int skip, int take, CancellationToken cancellationToken)
    {
        // Denied attempts are not accesses to the data: they stay in the denial trail only.
        var clinical = db.ClinicalAccessEvents.AsNoTracking()
            .Where(row => row.PatientId == patientId && row.Action != DeniedAction)
            .Select(row => new { row.OccurredAt, row.UserId, row.UnitId, Kind = Clinical, row.Resource, row.Action, row.Id });
        var registry = db.PatientChangedEvents.AsNoTracking()
            .Where(row => row.PatientId == patientId && row.Action != ViewedAction)
            .Select(row => new { row.OccurredAt, row.UserId, row.UnitId, Kind = Registry, Resource = RegistryResource, row.Action, row.Id });
        var all = clinical.Concat(registry);

        var total = await all.CountAsync(cancellationToken);
        var rows = await all
            .OrderByDescending(row => row.OccurredAt).ThenByDescending(row => row.Id)
            .Skip(skip).Take(take)
            .ToListAsync(cancellationToken);
        return new AccessLogRows(total, [.. rows.Select(row => new AccessLogRow(row.OccurredAt, row.UserId, row.UnitId, row.Kind, row.Resource, row.Action))]);
    }
}
