using System.Data.Common;
using Clinical.Notifications.Contracts;
using Clinical.Payments.Contracts;

namespace Clinical.Scheduling.Appointments;

/// <summary>
/// What each appointment change puts in the outbox, inside the transaction of the change itself.
/// Payloads carry ids and times only: no service, no clinical text (RN-31).
/// </summary>
internal sealed class AppointmentNotifications(INotificationOutbox outbox, IRefundDirectory refunds, TimeProvider clock)
{
    private static readonly TimeSpan Early = TimeSpan.FromHours(24);

    private static readonly TimeSpan Late = TimeSpan.FromHours(2);

    public static string ReminderKey(Guid appointmentId, string slot) => $"reminder:{appointmentId}:{slot}";

    public async Task OnCreatedAsync(DbTransaction transaction, Appointment appointment, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        await outbox.EnqueueAsync(transaction, appointment.TenantId, Message(NotificationTypes.AppointmentCreated, appointment), cancellationToken);
        await ScheduleRemindersAsync(transaction, appointment, cancellationToken);
        await AgendaChangedAsync(transaction, appointment, appointment.StartsAt, zone, cancellationToken);
    }

    public async Task OnRescheduledAsync(DbTransaction transaction, Appointment appointment, DateTimeOffset previousStart, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        await outbox.DiscardAsync(transaction, ReminderKeys(appointment.Id), cancellationToken);
        await outbox.EnqueueAsync(transaction, appointment.TenantId, Message(NotificationTypes.AppointmentRescheduled, appointment), cancellationToken);
        await ScheduleRemindersAsync(transaction, appointment, cancellationToken);
        await AgendaChangedAsync(transaction, appointment, appointment.StartsAt, zone, cancellationToken);
        if (DayOf(previousStart, zone) != DayOf(appointment.StartsAt, zone))
        {
            await AgendaChangedAsync(transaction, appointment, previousStart, zone, cancellationToken);
        }
    }

    /// <summary>
    /// Drops the reminders and tells the agenda. The patient is told unless <paramref name="notifyPatient"/> is false (LGPD erasure:
    /// the contact is being erased at the request of the holder). A cancellation by the clinic with money kept also warns the
    /// staff of the unit that a manual refund is due (RN-12); nothing is refunded automatically.
    /// </summary>
    public async Task OnCancelledAsync(DbTransaction transaction, Appointment appointment, TimeZoneInfo zone, CancellationToken cancellationToken, bool notifyPatient = true)
    {
        await outbox.DiscardAsync(transaction, ReminderKeys(appointment.Id), cancellationToken);
        if (notifyPatient)
        {
            await outbox.EnqueueAsync(transaction, appointment.TenantId, Message(NotificationTypes.AppointmentCancelled, appointment), cancellationToken);
        }

        await AgendaChangedAsync(transaction, appointment, appointment.StartsAt, zone, cancellationToken);
        if (appointment.Status == AppointmentStatus.CancelledByClinic
            && await refunds.NetPaidCentsAsync(appointment.TenantId, appointment.Id, cancellationToken) is var due and > 0)
        {
            await outbox.EnqueueAsync(
                transaction,
                appointment.TenantId,
                new OutboxMessage(
                    NotificationTypes.RefundDue,
                    null,
                    appointment.UnitId,
                    new Dictionary<string, string>
                    {
                        [NotificationPayload.AppointmentId] = appointment.Id.ToString(),
                        [NotificationPayload.UnitId] = appointment.UnitId.ToString(),
                        [NotificationPayload.AmountCents] = due.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    },
                    DedupKey: $"refund_due:{appointment.Id}"),
                cancellationToken);
        }
    }

    private static string[] ReminderKeys(Guid appointmentId) => [ReminderKey(appointmentId, "24h"), ReminderKey(appointmentId, "2h")];

    private async Task ScheduleRemindersAsync(DbTransaction transaction, Appointment appointment, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var (slot, lead, type) in new[] { ("24h", Early, NotificationTypes.Reminder24h), ("2h", Late, NotificationTypes.Reminder2h) })
        {
            var due = appointment.StartsAt - lead;
            if (due > now)
            {
                await outbox.EnqueueAsync(transaction, appointment.TenantId, Message(type, appointment) with { DeliverAfter = due, DedupKey = ReminderKey(appointment.Id, slot) }, cancellationToken);
            }
        }
    }

    private Task AgendaChangedAsync(DbTransaction transaction, Appointment appointment, DateTimeOffset moment, TimeZoneInfo zone, CancellationToken cancellationToken) =>
        outbox.EnqueueAsync(
            transaction,
            appointment.TenantId,
            new OutboxMessage(
                NotificationTypes.AgendaChanged,
                null,
                appointment.UnitId,
                new Dictionary<string, string> { [NotificationPayload.UnitId] = appointment.UnitId.ToString(), [NotificationPayload.Date] = DayOf(moment, zone) }),
            cancellationToken);

    private static string DayOf(DateTimeOffset moment, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(moment, zone).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static OutboxMessage Message(string type, Appointment appointment) =>
        new(
            type,
            appointment.PatientId,
            appointment.UnitId,
            new Dictionary<string, string>
            {
                [NotificationPayload.AppointmentId] = appointment.Id.ToString(),
                [NotificationPayload.UnitId] = appointment.UnitId.ToString(),
                [NotificationPayload.ClinicianId] = appointment.ClinicianUserId.ToString(),
                [NotificationPayload.StartsAt] = appointment.StartsAt.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            });
}
