using System.Security.Claims;
using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.SignalR;

namespace Clinical.Notifications.Realtime;

/// <summary>
/// Realtime channel. Group names come from the validated token only, never from the client, so a connection can
/// never join a group of another tenant or another account.
/// </summary>
public sealed class NotificationsHub(IMembershipDirectory memberships) : Hub
{
    public const string Path = "/hubs/notifications";

    public const string NotificationMethod = "notification";

    public const string AgendaChangedMethod = "agendaChanged";

    public const string RefundDueMethod = "refundDue";

    public static string AccountGroup(Guid userId) => $"account:{userId}";

    public static string UnitGroup(Guid tenantId, Guid unitId) => $"unit:{tenantId}:{unitId}";

    public override async Task OnConnectedAsync()
    {
        var principal = Context.User;
        if (principal is null || GuidClaim(principal, "sub") is not { } userId || GuidClaim(principal, "tid") is not { } tenantId)
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, AccountGroup(userId));
        if (GuidClaim(principal, "uid") is { } unitId && await IsStaffAsync(tenantId, unitId, userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, UnitGroup(tenantId, unitId));
        }

        await base.OnConnectedAsync();
    }

    // Unit events carry agenda data: only accounts with a team role in the active unit may listen (patients never).
    private async Task<bool> IsStaffAsync(Guid tenantId, Guid unitId, Guid userId)
    {
        foreach (var role in Enum.GetValues<TeamRole>())
        {
            if (await memberships.HasRoleAsync(tenantId, unitId, userId, role, Context.ConnectionAborted))
            {
                return true;
            }
        }

        return false;
    }

    // Token claim names are owned by Identity (sub = user, tid = tenant, uid = active unit); the token is already validated here.
    private static Guid? GuidClaim(ClaimsPrincipal principal, string type) =>
        Guid.TryParse(principal.FindFirst(type)?.Value, out var value) ? value : null;
}
