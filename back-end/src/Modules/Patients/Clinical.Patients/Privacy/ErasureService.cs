using System.Security.Cryptography;
using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Patients.Persistence;
using Clinical.Patients.Registry;
using Clinical.SharedKernel.Privacy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinical.Patients.Privacy;

/// <summary>
/// Anonymization of a patient (RF-PAC-12, RN-20). Irreversible and atomic: the module steps, the registry and the audit trail
/// share one transaction, so a failure anywhere leaves everything as it was. Registry data is cleaned; the medical record, the
/// payments (fiscal duty) and the audit trails stay, as the law requires (LGPD art. 16, I, and the 20 year record keeping).
/// </summary>
internal sealed class ErasureService(
    PatientsDbContext db,
    IEnumerable<IPatientErasureStep> steps,
    IPatientChangeRecorder audit,
    ICurrentUser user,
    TimeProvider clock)
{
    public const string LegalBasis = "LGPD art. 16, I (cumprimento de obrigacao legal) e guarda do prontuario por 20 anos (RN-20).";
    public const string ResponseText = "Cadastro anonimizado. O prontuario, os pagamentos e as trilhas de auditoria foram mantidos por obrigacao legal.";
    public const string RemovedDetails = "[removido na anonimizacao]";

    /// <summary>Throws <see cref="DbUpdateConcurrencyException"/> when another session closed the request first.</summary>
    public async Task EraseAsync(Guid patientId, DataSubjectRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var shared = transaction.GetDbTransaction();

        foreach (var step in steps)
        {
            await step.EraseAsync(patientId, now, shared, cancellationToken);
        }

        var patient = await db.Patients.FirstAsync(p => p.Id == patientId, cancellationToken);
        patient.FullName = $"Titular anonimizado {patient.Id.ToString("N")[..8]}";
        patient.SocialName = null;
        patient.SearchName = PatientMapper.SearchNameOf(patient.FullName, null);
        patient.CpfCipher = [];
        patient.CpfIndex = RandomNumberGenerator.GetBytes(32); // Unique per tenant, derived from nothing.
        patient.MobileCipher = [];
        patient.MobileIndex = [];
        patient.Email = null;
        patient.BirthDate = new DateOnly(patient.BirthDate.Year, 1, 1); // Age statistics stay, the person is not identified.
        PatientMapper.ApplyAddress(patient, null);
        patient.UserId = null;
        patient.AnonymizedAt = now;
        patient.UpdatedAt = now;
        patient.UpdatedBy = user.UserId;

        db.Guardianships.RemoveRange(await db.Guardianships.Where(link => link.PatientId == patientId).ToListAsync(cancellationToken));
        db.AccountLinks.RemoveRange(await db.AccountLinks.Where(link => link.PatientId == patientId).ToListAsync(cancellationToken));
        await DetachWardsAsync(patientId, now, cancellationToken);

        foreach (var export in await db.DataExports.Where(e => e.PatientId == patientId && e.Payload.Length > 0).ToListAsync(cancellationToken))
        {
            export.Payload = [];
            export.ExpiresAt = now;
        }

        foreach (var own in await db.DataSubjectRequests.Where(r => r.PatientId == patientId && r.Details != null).ToListAsync(cancellationToken))
        {
            own.Details = RemovedDetails;
        }

        request.Details = request.Details is null ? null : RemovedDetails;
        request.Status = DataSubjectRequest.Done;
        request.ResolvedAt = now;
        request.ResolvedBy = user.UserId;
        request.Response = ResponseText;
        request.LegalBasis = LegalBasis;
        await db.SaveChangesAsync(cancellationToken);

        await audit.RecordAsync(
            new PatientChangeEntry(patient.TenantId, user.UserId, user.UnitId, patientId, "anonymized", ["full_name", "social_name", "cpf", "mobile", "email", "address", "birth_date", "user_id", "guardians", "wards", "request_details"]),
            shared,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Links where the anonymized patient is the guardian go away; a minor left with no guardian is flagged.</summary>
    private async Task DetachWardsAsync(Guid patientId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var wardLinks = await db.Guardianships.Where(link => link.GuardianPatientId == patientId).ToListAsync(cancellationToken);
        if (wardLinks.Count == 0)
        {
            return;
        }

        db.Guardianships.RemoveRange(wardLinks);
        var wardIds = wardLinks.Select(link => link.PatientId).Distinct().ToList();
        var stillGuarded = await db.Guardianships
            .Where(link => wardIds.Contains(link.PatientId) && link.GuardianPatientId != patientId)
            .Select(link => link.PatientId)
            .Distinct()
            .ToListAsync(cancellationToken);
        foreach (var ward in await db.Patients.Where(p => wardIds.Contains(p.Id) && !stillGuarded.Contains(p.Id)).ToListAsync(cancellationToken))
        {
            ward.NeedsGuardian = true;
            ward.UpdatedAt = now;
            ward.UpdatedBy = user.UserId;
        }
    }
}
