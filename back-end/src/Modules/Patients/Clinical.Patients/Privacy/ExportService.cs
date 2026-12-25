using System.Text.Json;
using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Patients.Persistence;
using Clinical.Patients.Registry;
using Clinical.Patients.Security;
using Clinical.SharedKernel.Privacy;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Patients.Privacy;

/// <summary>
/// Builds the export file of one patient (RF-PAC-11, D-44): registry data plus what every module contributes. The system reads
/// the clinical data, nobody else sees it: the file is stored encrypted and only the data subject downloads it.
/// </summary>
internal sealed class ExportService(
    PatientsDbContext db,
    IFieldProtector protector,
    IEnumerable<IPatientDataSource> sources,
    IClinicalAccessRecorder clinicalAccess,
    ICurrentUser user,
    TimeProvider clock)
{
    public const string ExportResource = "data-export";
    public const string DownloadResource = "data-export-download";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<DataExport> GenerateAsync(Patient patient, DataSubjectRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var sections = new Dictionary<string, object>();
        foreach (var source in sources.OrderBy(source => source.Section, StringComparer.Ordinal))
        {
            sections[source.Section] = await source.ExportAsync(patient.Id, cancellationToken);
        }

        var document = new
        {
            generatedAt = now,
            patient = await RegistryAsync(patient, cancellationToken),
            consents = await db.Consents.AsNoTracking().Where(c => c.PatientId == patient.Id).OrderBy(c => c.AcceptedAt)
                .Select(c => new { c.Document, c.Version, c.Purpose, c.LegalBasis, c.AcceptedAt, c.Channel }).ToListAsync(cancellationToken),
            requests = await db.DataSubjectRequests.AsNoTracking().Where(r => r.PatientId == patient.Id).OrderBy(r => r.OpenedAt)
                .Select(r => new { r.Type, r.Status, r.OpenedAt, r.DueAt, r.ResolvedAt }).ToListAsync(cancellationToken),
            data = sections,
        };

        var export = new DataExport
        {
            Id = Guid.CreateVersion7(),
            TenantId = patient.TenantId,
            PatientId = patient.Id,
            RequestId = request.Id,
            Payload = protector.Protect(patient.TenantId, JsonSerializer.Serialize(document, Json)),
            CreatedAt = now,
            ExpiresAt = now.AddDays(DataExport.ValidDays),
        };
        db.DataExports.Add(export);
        request.Status = DataSubjectRequest.Done;
        request.ResolvedAt = now;
        request.ResolvedBy = null;
        request.Response = "export_ready";
        await db.SaveChangesAsync(cancellationToken);

        await clinicalAccess.RecordAsync(new ClinicalAccessEntry(patient.TenantId, user.UserId, user.UnitId, patient.Id, ExportResource, "read"), cancellationToken);
        return export;
    }

    /// <summary>Decrypts the file. Null when expired: the content is purged and cannot come back.</summary>
    public async Task<string?> ReadAsync(DataExport export, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (export.ExpiresAt <= now || export.Payload.Length == 0)
        {
            if (export.Payload.Length > 0)
            {
                export.Payload = [];
                await db.SaveChangesAsync(cancellationToken);
            }

            return null;
        }

        export.DownloadedAt ??= now;
        await db.SaveChangesAsync(cancellationToken);
        await clinicalAccess.RecordAsync(new ClinicalAccessEntry(export.TenantId, user.UserId, user.UnitId, export.PatientId, DownloadResource, "read"), cancellationToken);
        return protector.Unprotect(export.TenantId, export.Payload);
    }

    private async Task<object> RegistryAsync(Patient patient, CancellationToken cancellationToken)
    {
        var links = await db.Guardianships.AsNoTracking().Where(link => link.PatientId == patient.Id).ToListAsync(cancellationToken);
        var guardianIds = links.Select(link => link.GuardianPatientId).ToList();
        var names = await db.Patients.AsNoTracking().Where(p => guardianIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.FullName, cancellationToken);
        var guardians = links.Select(link => new { FullName = names.GetValueOrDefault(link.GuardianPatientId, string.Empty), link.Status }).ToList();
        return new
        {
            patient.Id,
            patient.FullName,
            patient.SocialName,
            Cpf = protector.Unprotect(patient.TenantId, patient.CpfCipher),
            patient.BirthDate,
            patient.Email,
            Mobile = protector.Unprotect(patient.TenantId, patient.MobileCipher),
            Address = PatientMapper.AddressOf(patient),
            patient.CreatedAt,
            Guardians = guardians,
        };
    }
}
