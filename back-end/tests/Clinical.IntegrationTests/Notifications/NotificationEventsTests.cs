using System.Data;
using System.Data.Common;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Notifications.Contracts;
using Clinical.Scheduling;
using Clinical.Scheduling.Appointments;
using Clinical.Scheduling.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Clinical.IntegrationTests.Notifications;

/// <summary>What appointment and payment changes put in the outbox, and what the patient finally receives.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class NotificationEventsTests(ApiFixture api) : NotificationsTestBase(api)
{
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(1);

    private static readonly string[] CreatedAndCancelled = ["Sua consulta foi agendada", "Sua consulta foi cancelada"];

    private async Task<(Scene Scene, string Email, AppointmentResponse Appointment, DateTimeOffset Start)> BookAsync()
    {
        var (scene, email) = await NewSceneWithMailAsync();
        var start = At(UniqueFar(DayOfWeek.Monday), 9);
        return (scene, email, await BookOkAsync(scene.Secretary.Token, scene, start), start);
    }

    [Fact]
    public async Task Booking_queues_the_notice_two_reminders_and_agenda_changed()
    {
        var (scene, _, _, start) = await BookAsync();

        var rows = await RowsAsync(scene.PatientId);

        Assert.Equal(
            [NotificationTypes.AppointmentCreated, NotificationTypes.Reminder24h, NotificationTypes.Reminder2h],
            rows.Select(row => row.Type).OrderBy(Rank).ToArray());
        Assert.Equal(start.AddHours(-24), rows.Single(row => row.Type == NotificationTypes.Reminder24h).DeliverAfter.ToUniversalTime(), Tolerance);
        Assert.Equal(start.AddHours(-2), rows.Single(row => row.Type == NotificationTypes.Reminder2h).DeliverAfter.ToUniversalTime(), Tolerance);
        Assert.All(rows, row => Assert.Equal("pending", row.Status));
        Assert.Single(await RowsAsync(unitId: scene.Unit, type: NotificationTypes.AgendaChanged), row => row.Payload.Contains(Day(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(start, Zone).DateTime)), StringComparison.Ordinal));
    }

    private static Appointment SoonAppointment(Scene scene, TimeSpan fromNow) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = scene.Tenant,
        UnitId = scene.Unit,
        ClinicianUserId = scene.Clinician.UserId,
        PatientId = scene.PatientId,
        StartsAt = DateTimeOffset.UtcNow + fromNow,
    };

    private static int Rank(string type) => type switch
    {
        NotificationTypes.AppointmentCreated => 0,
        NotificationTypes.Reminder24h => 1,
        _ => 2,
    };

    [Fact]
    public async Task Payload_has_ids_and_times_only()
    {
        var (scene, _, appointment, _) = await BookAsync();

        var rows = await RowsAsync(scene.PatientId);

        Assert.All(rows, row =>
        {
            Assert.DoesNotContain("Svc", row.Payload, StringComparison.Ordinal);
            Assert.Contains(appointment.Id.ToString(), row.Payload, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task Reschedule_discards_the_old_reminders_and_queues_new_ones()
    {
        var (scene, _, appointment, _) = await BookAsync();
        var newStart = At(UniqueFar(DayOfWeek.Tuesday), 10);

        var response = await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{appointment.Id}/reschedule", new RescheduleRequest(newStart, null));
        response.EnsureSuccessStatusCode();

        var rows = await RowsAsync(scene.PatientId);
        var reminders = rows.Where(row => row.Type is NotificationTypes.Reminder24h or NotificationTypes.Reminder2h).ToList();
        Assert.Equal(2, reminders.Count(row => row.Status == "discarded"));
        var pending = reminders.Where(row => row.Status == "pending").ToList();
        Assert.Equal(2, pending.Count);
        Assert.Equal(newStart.AddHours(-24), pending.Single(row => row.Type == NotificationTypes.Reminder24h).DeliverAfter.ToUniversalTime(), Tolerance);
        Assert.Single(rows, row => row.Type == NotificationTypes.AppointmentRescheduled);
    }

    [Fact]
    public async Task Cancel_discards_every_pending_reminder_and_queues_the_notice()
    {
        var (scene, email, appointment, _) = await BookAsync();

        (await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{appointment.Id}/cancel", new CancelRequest("clinic", "Clinic closed"))).EnsureSuccessStatusCode();
        await DispatchAsync();

        var rows = await RowsAsync(scene.PatientId);
        Assert.DoesNotContain(rows, row => row.Type is NotificationTypes.Reminder24h or NotificationTypes.Reminder2h && row.Status == "pending");
        Assert.Single(rows, row => row.Type == NotificationTypes.AppointmentCancelled);
        Assert.Equivalent(CreatedAndCancelled, Emails.To(email).Select(mail => mail.Subject).ToArray());
        await DispatchAsync(ahead: TimeSpan.FromDays(60));
        Assert.Equal(2, Emails.To(email).Count);
    }

    [Fact]
    public async Task Confirming_does_not_queue_mail()
    {
        var (scene, _, appointment, _) = await BookAsync();
        var before = (await RowsAsync(scene.PatientId)).Count;

        (await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{appointment.Id}/confirm")).EnsureSuccessStatusCode();

        Assert.Equal(before, (await RowsAsync(scene.PatientId)).Count);
    }

    [Fact]
    public async Task Rejected_booking_leaves_nothing_in_the_outbox()
    {
        var (scene, _, _, start) = await BookAsync();
        var before = (await RowsAsync(scene.PatientId)).Count;

        var response = await BookAsync(scene.Secretary.Token, scene, start);

        Assert.Equal(System.Net.HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(before, (await RowsAsync(scene.PatientId)).Count);
    }

    [Fact]
    public async Task Rollback_of_the_producing_transaction_drops_the_message()
    {
        var scene = await NewSceneAsync();
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.ApiConnectionString);
        await using (var bind = new NpgsqlCommand("SELECT set_config('app.tenant_id', @t, false)", connection))
        {
            bind.Parameters.AddWithValue("t", TenantA.ToString());
            await bind.ExecuteNonQueryAsync(Ct);
        }

        await using (var transaction = await connection.BeginTransactionAsync(Ct))
        {
            await Api.Services.GetRequiredService<INotificationOutbox>()
                .EnqueueAsync(transaction, TenantA, Created(scene.PatientId, scene.Unit, scene.Clinician.UserId, DateTimeOffset.UtcNow.AddDays(14)), Ct);
            await transaction.RollbackAsync(Ct);
        }

        Assert.Empty(await RowsAsync(scene.PatientId));
    }

    [Fact]
    public async Task Reminders_already_in_the_past_are_not_queued()
    {
        var scene = await NewSceneAsync();
        var outbox = new CapturingOutbox();
        var notifications = new AppointmentNotifications(outbox, new NoMoneyHeld(), TimeProvider.System);
        var appointment = SoonAppointment(scene, TimeSpan.FromHours(1));

        await notifications.OnCreatedAsync(new NullTransaction(), appointment, TimeZoneInfo.Utc, Ct);

        Assert.DoesNotContain(outbox.Messages, message => message.Type is NotificationTypes.Reminder24h or NotificationTypes.Reminder2h);
        Assert.Contains(outbox.Messages, message => message.Type == NotificationTypes.AppointmentCreated);
    }

    [Fact]
    public async Task Late_reminder_is_queued_when_only_the_24_hour_one_is_past()
    {
        var scene = await NewSceneAsync();
        var outbox = new CapturingOutbox();
        var notifications = new AppointmentNotifications(outbox, new NoMoneyHeld(), TimeProvider.System);
        var appointment = SoonAppointment(scene, TimeSpan.FromHours(10));

        await notifications.OnCreatedAsync(new NullTransaction(), appointment, TimeZoneInfo.Utc, Ct);

        Assert.Single(outbox.Messages, message => message.Type == NotificationTypes.Reminder2h);
        Assert.DoesNotContain(outbox.Messages, message => message.Type == NotificationTypes.Reminder24h);
    }

    [Fact]
    public async Task Payment_and_partial_refund_queue_receipts_without_the_service_name()
    {
        var (scene, email, appointment, _) = await BookAsync();
        var paid = await PayOkAsync(scene.Secretary.Token, appointment.Id, ServiceCents);
        (await RefundAsync(scene.Secretary.Token, paid.Payments[0].Id, 4_000)).EnsureSuccessStatusCode();

        await DispatchAsync();

        var receipts = Emails.To(email).Where(mail => mail.Subject is "Recibo de pagamento" or "Estorno registrado").ToList();
        var payment = Assert.Single(receipts, mail => mail.Subject == "Recibo de pagamento");
        var refund = Assert.Single(receipts, mail => mail.Subject == "Estorno registrado");
        Assert.Contains("R$ 100,00", payment.Text);
        Assert.Contains("R$ 40,00", refund.Text);
        Assert.All(receipts, mail => Assert.DoesNotContain("Svc", mail.Text, StringComparison.Ordinal));
        Assert.All(receipts, mail => Assert.DoesNotContain("Svc", mail.Html, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Rejected_payment_queues_no_receipt()
    {
        var (scene, _, appointment, _) = await BookAsync();
        var before = (await RowsAsync(scene.PatientId, type: NotificationTypes.PaymentReceipt)).Count;

        var response = await PayAsync(scene.Secretary.Token, appointment.Id, ServiceCents * 10);

        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal(before, (await RowsAsync(scene.PatientId, type: NotificationTypes.PaymentReceipt)).Count);
    }

    [Fact]
    public async Task Booking_mail_reaches_the_patient_with_date_unit_and_clinician_but_without_the_service()
    {
        var (scene, email, _, start) = await BookAsync();

        await DispatchAsync();

        var mail = Assert.Single(Emails.To(email), message => message.Subject == "Sua consulta foi agendada");
        var local = TimeZoneInfo.ConvertTime(start, Zone);
        Assert.Contains($"{local:dd/MM/yyyy} às {local:HH:mm}", mail.Text);
        Assert.Contains("Unit ", mail.Text);
        Assert.Contains("Test User", mail.Text);
        Assert.DoesNotContain("Svc", mail.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Svc", mail.Html, StringComparison.Ordinal);
        Assert.DoesNotContain(scene.ServiceId.ToString(), mail.Text, StringComparison.Ordinal);
    }

    private sealed class CapturingOutbox : INotificationOutbox
    {
        public List<OutboxMessage> Messages { get; } = [];

        public Task EnqueueAsync(DbTransaction transaction, Guid tenantId, OutboxMessage message, CancellationToken cancellationToken)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }

        public Task<int> DiscardAsync(DbTransaction transaction, IReadOnlyCollection<string> dedupKeys, CancellationToken cancellationToken) => Task.FromResult(0);
    }

    private sealed class NullTransaction : DbTransaction
    {
        public override IsolationLevel IsolationLevel => IsolationLevel.ReadCommitted;

        protected override DbConnection? DbConnection => null;

        public override void Commit()
        {
        }

        public override void Rollback()
        {
        }
    }
}

/// <summary>No charge behind the appointment: the refund warning never fires.</summary>
internal sealed class NoMoneyHeld : Clinical.Payments.Contracts.IRefundDirectory
{
    public Task<long> NetPaidCentsAsync(Guid tenantId, Guid appointmentId, CancellationToken cancellationToken) => Task.FromResult(0L);
}
