using System.Text.Json;
using Clinical.Identity.Contracts;
using Clinical.Notifications.Contracts;
using Clinical.Notifications.Email;
using Clinical.Notifications.Persistence;
using Clinical.Notifications.Realtime;
using Clinical.Organizations.Contracts;
using Clinical.Patients.Contracts;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Clinical.Notifications.Delivery;

public sealed class DispatcherOptions
{
    public const string Section = "Notifications:Dispatcher";

    public bool Enabled { get; set; } = true;

    public int PollSeconds { get; set; } = 5;

    public int BatchSize { get; set; } = 20;

    public int MaxAttempts { get; set; } = 5;

    public int BaseBackoffSeconds { get; set; } = 30;

    public string AppBaseUrl { get; set; } = "http://localhost:4200";
}

/// <summary>
/// Delivers due outbox messages. Tenants come from the SECURITY DEFINER function (ids only); every tenant is then
/// processed as <c>clinical_app</c> under RLS, with <c>FOR UPDATE SKIP LOCKED</c> so replicas never send the same message twice.
/// </summary>
public sealed partial class OutboxDispatcher(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    IOptions<DispatcherOptions> options,
    ILogger<OutboxDispatcher> logger)
{
    /// <summary>Processes everything due now. Returns the number of messages that were taken (sent, retried, dead or skipped).</summary>
    public async Task<int> RunOnceAsync(CancellationToken cancellationToken)
    {
        var tenants = await DueTenantsAsync(cancellationToken);
        var handled = 0;
        foreach (var tenantId in tenants)
        {
            int batch;
            do
            {
                batch = await ProcessTenantBatchAsync(tenantId, cancellationToken);
                handled += batch;
            }
            while (batch >= options.Value.BatchSize);
        }

        return handled;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox message {MessageId} failed on attempt {Attempt} ({Error}); status {Status}")]
    private partial void LogDeliveryFailed(Guid messageId, int attempt, string? error, string status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Realtime push failed ({Error})")]
    private partial void LogPushFailed(string error);

    private async Task<IReadOnlyList<Guid>> DueTenantsAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var now = clock.GetUtcNow();
        return await db.Database.SqlQuery<Guid>($"SELECT tenant_id AS \"Value\" FROM notifications.due_tenants({now})").ToListAsync(cancellationToken);
    }

    private async Task<int> ProcessTenantBatchAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        var now = clock.GetUtcNow();
        var settings = options.Value;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var rows = await db.OutboxMessages
            .FromSql($"""
                SELECT * FROM notifications.outbox_messages
                WHERE status = 'pending' AND next_attempt_at <= {now}
                ORDER BY next_attempt_at, id
                LIMIT {settings.BatchSize}
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);

        var pushes = new List<Func<IRealtimePublisher, CancellationToken, Task>>();
        foreach (var row in rows)
        {
            try
            {
                await DeliverAsync(scope.ServiceProvider, db, tenantId, row, now, pushes, cancellationToken);
                row.Status = OutboxStatus.Sent;
                row.ProcessedAt = now;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                row.Attempts++;
                row.LastError = ex.GetType().Name;
                if (row.Attempts >= settings.MaxAttempts)
                {
                    row.Status = OutboxStatus.Dead;
                    row.ProcessedAt = now;
                }
                else
                {
                    row.NextAttemptAt = now + TimeSpan.FromSeconds(settings.BaseBackoffSeconds * Math.Pow(2, row.Attempts - 1));
                }

                // Type name only: an SMTP error message can echo the recipient address.
                LogDeliveryFailed(row.Id, row.Attempts, row.LastError, row.Status);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var publisher = scope.ServiceProvider.GetRequiredService<IRealtimePublisher>();
        foreach (var push in pushes)
        {
            try
            {
                await push(publisher, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogPushFailed(ex.GetType().Name);
            }
        }

        return rows.Count;
    }

    private async Task DeliverAsync(
        IServiceProvider services,
        NotificationsDbContext db,
        Guid tenantId,
        OutboxEntry row,
        DateTimeOffset now,
        List<Func<IRealtimePublisher, CancellationToken, Task>> pushes,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<Dictionary<string, string>>(row.Payload) ?? [];
        if (row.Type == NotificationTypes.AgendaChanged)
        {
            if (row.UnitId is { } agendaUnit)
            {
                var date = payload.GetValueOrDefault(NotificationPayload.Date) ?? string.Empty;
                pushes.Add((publisher, token) => publisher.AgendaChangedAsync(tenantId, agendaUnit, date, token));
            }

            return;
        }

        if (row.Type == NotificationTypes.RefundDue)
        {
            if (row.UnitId is { } refundUnit
                && Guid.TryParse(payload.GetValueOrDefault(NotificationPayload.AppointmentId), out var refundAppointment)
                && long.TryParse(payload.GetValueOrDefault(NotificationPayload.AmountCents), System.Globalization.CultureInfo.InvariantCulture, out var refundCents))
            {
                pushes.Add((publisher, token) => publisher.RefundDueAsync(tenantId, refundUnit, refundAppointment, refundCents, token));
            }

            return;
        }

        if (row.Type == NotificationTypes.OrganizationAdminInvite)
        {
            await SendAdminInviteAsync(services, payload, cancellationToken);
            return;
        }

        if (row.Type == NotificationTypes.TeamInvitation)
        {
            await SendTeamInvitationAsync(services, payload, cancellationToken);
            return;
        }

        if (row.Type == NotificationTypes.PatientAccountLink)
        {
            await SendAccountLinkAsync(services, payload, cancellationToken);
            return;
        }

        if (!NotificationTemplates.IsKnown(row.Type))
        {
            throw new InvalidOperationException("Unknown outbox type.");
        }

        var patients = services.GetRequiredService<IPatientDirectory>();
        var contact = row.PatientId is { } patientId
            ? (await patients.FindAsync(tenantId, [patientId], cancellationToken)) is [{ } found, ..] ? found : null
            : null;
        if (contact is null)
        {
            return; // Patient is gone: nothing to deliver, not an error.
        }

        var rendered = NotificationTemplates.Render(row.Type, await BuildModelAsync(services, tenantId, row, payload, contact, cancellationToken));
        if (!string.IsNullOrWhiteSpace(contact.Email))
        {
            await services.GetRequiredService<IEmailSender>().SendAsync(new EmailMessage(contact.Email, rendered.Subject, rendered.Html, rendered.Text), cancellationToken);
        }

        if (contact.UserId is { } userId)
        {
            var entry = new UserNotification
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId,
                UserId = userId,
                Type = row.Type,
                Title = rendered.Title,
                Body = rendered.InAppBody.Length > 300 ? rendered.InAppBody[..300] : rendered.InAppBody,
                CreatedAt = now,
                OutboxId = row.Id,
            };
            db.UserNotifications.Add(entry);
            var pushed = new NotificationEvent(entry.Id, entry.Type, entry.Title);
            pushes.Add((publisher, token) => publisher.NotifyAccountAsync(userId, pushed, token));
        }
    }

    private async Task SendAdminInviteAsync(IServiceProvider services, Dictionary<string, string> payload, CancellationToken cancellationToken)
    {
        if (!payload.TryGetValue(NotificationPayload.Email, out var email)
            || !payload.TryGetValue(NotificationPayload.Token, out var token)
            || string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException("Invite payload is incomplete.");
        }

        var link = $"{options.Value.AppBaseUrl.TrimEnd('/')}/accept-invite?token={Uri.EscapeDataString(token)}";
        var rendered = NotificationTemplates.RenderAdminInvite(payload.GetValueOrDefault(NotificationPayload.OrganizationName) ?? string.Empty, link);
        await services.GetRequiredService<IEmailSender>().SendAsync(new EmailMessage(email, rendered.Subject, rendered.Html, rendered.Text), cancellationToken);
    }

    private async Task SendTeamInvitationAsync(IServiceProvider services, Dictionary<string, string> payload, CancellationToken cancellationToken)
    {
        if (!payload.TryGetValue(NotificationPayload.Email, out var email)
            || !payload.TryGetValue(NotificationPayload.Token, out var token)
            || string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException("Invitation payload is incomplete.");
        }

        var link = $"{options.Value.AppBaseUrl.TrimEnd('/')}/aceitar-convite?token={Uri.EscapeDataString(token)}";
        var rendered = NotificationTemplates.RenderTeamInvitation(
            payload.GetValueOrDefault(NotificationPayload.OrganizationName) ?? string.Empty,
            payload.GetValueOrDefault(NotificationPayload.UnitName) ?? string.Empty,
            NotificationTemplates.RoleLabel(payload.GetValueOrDefault(NotificationPayload.Role)),
            link);
        await services.GetRequiredService<IEmailSender>().SendAsync(new EmailMessage(email, rendered.Subject, rendered.Html, rendered.Text), cancellationToken);
    }

    private async Task SendAccountLinkAsync(IServiceProvider services, Dictionary<string, string> payload, CancellationToken cancellationToken)
    {
        if (!payload.TryGetValue(NotificationPayload.Email, out var email)
            || !payload.TryGetValue(NotificationPayload.Token, out var token)
            || string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException("Account link payload is incomplete.");
        }

        var link = $"{options.Value.AppBaseUrl.TrimEnd('/')}/confirm-account-link?token={Uri.EscapeDataString(token)}";
        var rendered = NotificationTemplates.RenderAccountLink(payload.GetValueOrDefault(NotificationPayload.OrganizationName) ?? string.Empty, link);
        await services.GetRequiredService<IEmailSender>().SendAsync(new EmailMessage(email, rendered.Subject, rendered.Html, rendered.Text), cancellationToken);
    }

    private async Task<TemplateModel> BuildModelAsync(
        IServiceProvider services,
        Guid tenantId,
        OutboxEntry row,
        Dictionary<string, string> payload,
        PatientContact contact,
        CancellationToken cancellationToken)
    {
        var name = FirstName(contact.SocialName ?? contact.FullName);
        var link = options.Value.AppBaseUrl;
        string? unitName = null;
        TimeZoneInfo zone = TimeZoneInfo.Utc;
        if (row.UnitId is { } unitId
            && (await services.GetRequiredService<IUnitDirectory>().FindUnitsAsync(tenantId, [unitId], cancellationToken)) is [{ } unit, ..])
        {
            unitName = unit.Name;
            zone = ZoneOf(unit.TimeZone);
        }

        if (row.Type is NotificationTypes.PaymentReceipt or NotificationTypes.RefundReceipt)
        {
            long? cents = long.TryParse(payload.GetValueOrDefault(NotificationPayload.AmountCents), out var parsed) ? parsed : null;
            return new TemplateModel(name, UnitName: unitName, AmountCents: cents, MethodLabel: NotificationTemplates.MethodLabel(payload.GetValueOrDefault(NotificationPayload.Method)), Link: link);
        }

        DateTimeOffset? local = DateTimeOffset.TryParse(payload.GetValueOrDefault(NotificationPayload.StartsAt), out var starts)
            ? TimeZoneInfo.ConvertTime(starts, zone)
            : null;
        string? clinician = null;
        if (Guid.TryParse(payload.GetValueOrDefault(NotificationPayload.ClinicianId), out var clinicianId))
        {
            var names = await services.GetRequiredService<IMembershipDirectory>().FindNamesAsync(tenantId, [clinicianId], cancellationToken);
            clinician = names.GetValueOrDefault(clinicianId);
        }

        return new TemplateModel(name, local, unitName, clinician, Link: link);
    }

    private static string FirstName(string fullName) => fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? fullName;

    private static TimeZoneInfo ZoneOf(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
