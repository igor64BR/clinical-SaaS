using Microsoft.AspNetCore.SignalR;

namespace Clinical.Notifications.Realtime;

/// <summary>Pushes to SignalR groups. Failures never break delivery: realtime is best effort, the history is the record.</summary>
public interface IRealtimePublisher
{
    Task NotifyAccountAsync(Guid userId, object notification, CancellationToken cancellationToken);

    Task AgendaChangedAsync(Guid tenantId, Guid unitId, string day, CancellationToken cancellationToken);

    Task RefundDueAsync(Guid tenantId, Guid unitId, Guid appointmentId, long amountCents, CancellationToken cancellationToken);
}

internal sealed class SignalRRealtimePublisher(IHubContext<NotificationsHub> hub) : IRealtimePublisher
{
    public Task NotifyAccountAsync(Guid userId, object notification, CancellationToken cancellationToken) =>
        hub.Clients.Group(NotificationsHub.AccountGroup(userId)).SendAsync(NotificationsHub.NotificationMethod, notification, cancellationToken);

    public Task AgendaChangedAsync(Guid tenantId, Guid unitId, string day, CancellationToken cancellationToken) =>
        hub.Clients.Group(NotificationsHub.UnitGroup(tenantId, unitId))
            .SendAsync(NotificationsHub.AgendaChangedMethod, new AgendaChangedEvent(unitId, day), cancellationToken);

    public Task RefundDueAsync(Guid tenantId, Guid unitId, Guid appointmentId, long amountCents, CancellationToken cancellationToken) =>
        hub.Clients.Group(NotificationsHub.UnitGroup(tenantId, unitId))
            .SendAsync(NotificationsHub.RefundDueMethod, new RefundDueEvent(unitId, appointmentId, amountCents), cancellationToken);
}

/// <summary>Staff payload: where and which day changed. The client reloads; nothing else travels.</summary>
public sealed record AgendaChangedEvent(Guid UnitId, string Date);

/// <summary>Staff payload: a refund to hand back (RN-12). Ids and amount only; the client reloads the pending list.</summary>
public sealed record RefundDueEvent(Guid UnitId, Guid AppointmentId, long AmountCents);

/// <summary>Account payload: id, type and a title free of clinical data.</summary>
public sealed record NotificationEvent(Guid Id, string Type, string Title);
