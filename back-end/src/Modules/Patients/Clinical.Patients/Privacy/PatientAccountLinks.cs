using Clinical.Identity.Contracts;
using Clinical.Patients.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Patients.Privacy;

/// <summary>Answers "is this account a patient here?" for the policy <c>privacy.self</c> and the sign in.</summary>
internal sealed class PatientAccountLinks(PatientsDbContext db) : IPatientAccountLinks
{
    public Task<bool> IsLinkedAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken) =>
        db.Patients.AsNoTracking().AnyAsync(patient => patient.TenantId == tenantId && patient.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Guid>> FindTenantIdsAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Patients.AsNoTracking().IgnoreQueryFilters()
            .Where(patient => patient.UserId == userId)
            .Select(patient => patient.TenantId)
            .Distinct()
            .ToListAsync(cancellationToken);
}
