using System.Data.Common;
using Clinical.Scheduling.Persistence;
using Clinical.SharedKernel.Persistence;
using Clinical.SharedKernel.Privacy;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Scheduling.Appointments;

/// <summary>Appointments of a patient in the data export (LGPD art. 18 II).</summary>
internal sealed class AppointmentDataSource(SchedulingDbContext db) : IPatientDataSource
{
    public string Section => "appointments";

    public async Task<object> ExportAsync(Guid patientId, CancellationToken cancellationToken) =>
        await db.Appointments.AsNoTracking()
            .Where(a => a.PatientId == patientId)
            .OrderBy(a => a.StartsAt).ThenBy(a => a.Id)
            .Select(a => new { a.Id, a.UnitId, a.ServiceName, a.StartsAt, a.EndsAt, Status = a.Status.ToString(), a.CancelReason, a.CreatedAt })
            .ToListAsync(cancellationToken);
}

/// <summary>
/// Erasure of a patient: appointments still ahead are cancelled by the clinic. Past appointments stay (they back the medical
/// record and the payments). No notification goes to the erased contact.
/// </summary>
internal sealed class AppointmentErasureStep(SchedulingDbContext db) : IPatientErasureStep
{
    public const string Reason = "patient_data_erased";

    private static readonly AppointmentStatus[] Live = [AppointmentStatus.AwaitingPayment, AppointmentStatus.AwaitingConfirmation, AppointmentStatus.Confirmed];

    public async Task EraseAsync(Guid patientId, DateTimeOffset now, DbTransaction transaction, CancellationToken cancellationToken)
    {
        await db.Database.JoinAsync(transaction, cancellationToken);
        var future = await db.Appointments
            .Where(a => a.PatientId == patientId && a.StartsAt > now && Live.Contains(a.Status))
            .ToListAsync(cancellationToken);
        foreach (var appointment in future)
        {
            appointment.Status = AppointmentStatus.CancelledByClinic;
            appointment.CancelReason = Reason;
            appointment.UpdatedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        await db.Database.LeaveAsync(cancellationToken);
    }
}
