using Clinical.Scheduling.Persistence;
using Clinical.SharedKernel.Privacy;
using Clinical.Organizations.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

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
/// record and the payments). Reminders are dropped and the agenda is told, in the same transaction; the erased contact gets no
/// message. Money already paid becomes a pending refund for the staff (RN-12), never an automatic refund.
/// </summary>
internal sealed class AppointmentErasureStep(SchedulingDbContext db, AppointmentNotifications notifications, IUnitDirectory units) : IPatientErasureStep
{
    public const string Reason = "patient_data_erased";

    private const string DefaultZone = "America/Sao_Paulo";

    private static readonly AppointmentStatus[] Live = [AppointmentStatus.AwaitingPayment, AppointmentStatus.AwaitingConfirmation, AppointmentStatus.Confirmed];

    public async Task EraseAsync(Guid patientId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var future = await db.Appointments
            .Where(a => a.PatientId == patientId && a.StartsAt > now && Live.Contains(a.Status))
            .ToListAsync(cancellationToken);
        if (future.Count == 0)
        {
            return;
        }

        foreach (var appointment in future)
        {
            appointment.Status = AppointmentStatus.CancelledByClinic;
            appointment.CancelReason = Reason;
            appointment.UpdatedAt = now;
        }

        var zones = (await units.FindUnitsAsync(future[0].TenantId, [.. future.Select(a => a.UnitId).Distinct()], cancellationToken))
            .ToDictionary(unit => unit.Id, unit => ZoneOf(unit.TimeZone));
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        foreach (var appointment in future)
        {
            var zone = zones.GetValueOrDefault(appointment.UnitId) ?? ZoneOf(DefaultZone);
            await notifications.OnCancelledAsync(transaction.GetDbTransaction(), appointment, zone, cancellationToken, notifyPatient: false);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static TimeZoneInfo ZoneOf(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(DefaultZone);
        }
    }
}
