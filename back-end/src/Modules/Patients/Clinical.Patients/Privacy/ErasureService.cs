using System.Security.Cryptography;
using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Patients.Persistence;
using Clinical.Patients.Registry;
using Clinical.SharedKernel.Privacy;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Patients.Privacy;

/// <summary>
/// Anonymization of a patient (RF-PAC-12, RN-20). Irreversible. Registry data is cleaned; the medical record, the payments (fiscal
/// duty) and the audit trails stay, as the law requires (LGPD art. 16, I, and the 20 year record keeping).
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

    public async Task EraseAsync(Guid patientId, DataSubjectRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var step in steps)
        {
            await step.EraseAsync(patientId, now, cancellationToken);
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
        PatientMapper.ApplyAddress(patient, null);
        patient.UserId = null;
        patient.AnonymizedAt = now;
        patient.UpdatedAt = now;
        patient.UpdatedBy = user.UserId;

        db.Guardianships.RemoveRange(await db.Guardianships.Where(link => link.PatientId == patientId).ToListAsync(cancellationToken));
        db.AccountLinks.RemoveRange(await db.AccountLinks.Where(link => link.PatientId == patientId).ToListAsync(cancellationToken));
        foreach (var export in await db.DataExports.Where(e => e.PatientId == patientId && e.Payload.Length > 0).ToListAsync(cancellationToken))
        {
            export.Payload = [];
            export.ExpiresAt = now;
        }

        request.Status = DataSubjectRequest.Done;
        request.ResolvedAt = now;
        request.ResolvedBy = user.UserId;
        request.Response = ResponseText;
        request.LegalBasis = LegalBasis;
        await db.SaveChangesAsync(cancellationToken);

        await audit.RecordAsync(
            new PatientChangeEntry(patient.TenantId, user.UserId, user.UnitId, patientId, "anonymized", ["full_name", "social_name", "cpf", "mobile", "email", "address", "user_id", "guardians"]),
            cancellationToken);
    }
}
