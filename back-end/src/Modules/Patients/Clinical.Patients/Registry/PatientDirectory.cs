using System.Security.Cryptography;
using Clinical.Patients.Contracts;
using Clinical.Patients.Persistence;
using Clinical.Patients.Security;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Patients.Registry;

/// <summary>Cross-module patient lookup. Runs in its own scope bound to the requested tenant, so RLS applies.</summary>
internal sealed class PatientDirectory(IServiceScopeFactory scopes) : IPatientDirectory
{
    public async Task<IReadOnlyList<PatientContact>> FindAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> patientIds,
        CancellationToken cancellationToken)
    {
        if (patientIds.Count == 0)
        {
            return [];
        }

        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();
        var protector = scope.ServiceProvider.GetRequiredService<IFieldProtector>();
        var ids = patientIds.Distinct().ToList();
        var rows = await db.Patients.AsNoTracking()
            .Where(patient => ids.Contains(patient.Id))
            .Select(patient => new { patient.Id, patient.FullName, patient.SocialName, patient.MobileCipher, patient.Email, patient.UserId })
            .ToListAsync(cancellationToken);
        return rows.Select(row => new PatientContact(row.Id, row.FullName, row.SocialName, Mobile(protector, tenantId, row.MobileCipher), row.Email, row.UserId)).ToList();
    }

    public async Task<PatientContact?> FindByUserAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();
        var id = await db.Patients.AsNoTracking()
            .Where(patient => patient.TenantId == tenantId && patient.UserId == userId && patient.AnonymizedAt == null)
            .Select(patient => (Guid?)patient.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (id is not { } found)
        {
            return null;
        }

        var contacts = await FindAsync(tenantId, [found], cancellationToken);
        return contacts.Count > 0 ? contacts[0] : null;
    }

    private static string? Mobile(IFieldProtector protector, Guid tenantId, byte[] cipher)
    {
        if (cipher.Length == 0)
        {
            return null;
        }

        try
        {
            return protector.Unprotect(tenantId, cipher);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
