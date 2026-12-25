using Clinical.Dentistry.Persistence;
using Clinical.SharedKernel.Privacy;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Dentistry;

/// <summary>Odontogram and treatment plans of a patient in the data export. Never erased (RN-20).</summary>
internal sealed class DentistryDataSource(DentistryDbContext db) : IPatientDataSource
{
    public string Section => "dentistry";

    public async Task<object> ExportAsync(Guid patientId, CancellationToken cancellationToken)
    {
        var entries = await db.OdontogramEntries.AsNoTracking()
            .Where(e => e.PatientId == patientId)
            .OrderBy(e => e.RecordedAt).ThenBy(e => e.Id)
            .Select(e => new { e.Id, e.Tooth, e.Faces, e.Kind, e.Code, e.Status, e.RecordedAt, e.VoidsEntryId, e.VoidReason })
            .ToListAsync(cancellationToken);
        var plans = await db.TreatmentPlans.AsNoTracking()
            .Where(p => p.PatientId == patientId)
            .OrderBy(p => p.Version).ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);
        var planIds = plans.Select(p => p.Id).ToList();
        var items = await db.TreatmentPlanItems.AsNoTracking()
            .Where(i => planIds.Contains(i.PlanId))
            .OrderBy(i => i.Stage).ThenBy(i => i.Position)
            .ToListAsync(cancellationToken);
        return new
        {
            Odontogram = entries,
            TreatmentPlans = plans.Select(p => new
            {
                p.Id,
                p.Version,
                p.Status,
                p.CreatedAt,
                Items = items.Where(i => i.PlanId == p.Id).Select(i => new { i.ProcedureId, i.Tooth, i.Faces, i.Quantity, i.UnitPrice, i.Stage, i.Status }).ToList(),
            }).ToList(),
        };
    }
}
