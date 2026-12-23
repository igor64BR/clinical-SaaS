using Clinical.MedicalRecords.Contracts;
using Clinical.MedicalRecords.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.MedicalRecords;

/// <summary>
/// Cross-module read of evolutions. Tables are RLS-protected, so each lookup runs in its own scope bound
/// to the requested tenant: the caller never widens its own tenant context.
/// </summary>
internal sealed class EvolutionDirectory(IServiceScopeFactory scopes) : IEvolutionDirectory
{
    public async Task<bool> BelongsToAsync(Guid tenantId, Guid evolutionId, Guid patientId, Guid authorUserId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<MedicalRecordsDbContext>();
        return await db.Evolutions.AsNoTracking().AnyAsync(
            evolution => evolution.Id == evolutionId
                && evolution.AuthorUserId == authorUserId
                && db.MedicalRecords.Any(record => record.Id == evolution.MedicalRecordId && record.PatientId == patientId),
            cancellationToken);
    }
}
