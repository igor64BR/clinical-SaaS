using Clinical.Identity.Contracts;
using Clinical.Notifications.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Notifications;

public sealed record NotificationResponse(Guid Id, string Type, string Title, string Body, DateTimeOffset CreatedAt, bool IsRead);

public sealed record NotificationPageResponse(int Page, int PageSize, int Total, IReadOnlyList<NotificationResponse> Items);

public sealed record UnreadCountResponse(int Count);

public sealed record ReadAllResponse(int Updated);

/// <summary>In-app history. Every query is scoped to the caller account on top of the tenant RLS.</summary>
public static class NotificationEndpoints
{
    private const int DefaultPageSize = 20;

    private const int MaxPageSize = 50;

    private const int MaxPage = 10_000;

    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/notifications").WithTags("Notifications");

        group.MapGet("/", ListAsync)
            .RequirePermission(Permissions.NotificationsRead)
            .Produces<NotificationPageResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/unread-count", UnreadCountAsync)
            .RequirePermission(Permissions.NotificationsRead)
            .Produces<UnreadCountResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/{id:guid}/read", MarkReadAsync)
            .RequirePermission(Permissions.NotificationsRead)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/read-all", ReadAllAsync)
            .RequirePermission(Permissions.NotificationsRead)
            .Produces<ReadAllResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return routes;
    }

    private static async Task<IResult> ListAsync(int? page, int? pageSize, ICurrentUser user, NotificationsDbContext db, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } userId)
        {
            return Results.Unauthorized();
        }

        var size = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
        var number = Math.Clamp(page ?? 1, 1, MaxPage);
        var mine = db.UserNotifications.AsNoTracking().Where(entry => entry.UserId == userId);
        var total = await mine.CountAsync(cancellationToken);
        var items = await mine
            .OrderByDescending(entry => entry.CreatedAt).ThenByDescending(entry => entry.Id)
            .Skip((number - 1) * size).Take(size)
            .Select(entry => new NotificationResponse(entry.Id, entry.Type, entry.Title, entry.Body, entry.CreatedAt, entry.ReadAt != null))
            .ToListAsync(cancellationToken);
        return Results.Ok(new NotificationPageResponse(number, size, total, items));
    }

    private static async Task<IResult> UnreadCountAsync(ICurrentUser user, NotificationsDbContext db, CancellationToken cancellationToken) =>
        user.UserId is { } userId
            ? Results.Ok(new UnreadCountResponse(await db.UserNotifications.CountAsync(entry => entry.UserId == userId && entry.ReadAt == null, cancellationToken)))
            : Results.Unauthorized();

    private static async Task<IResult> MarkReadAsync(Guid id, ICurrentUser user, NotificationsDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } userId)
        {
            return Results.Unauthorized();
        }

        var entry = await db.UserNotifications.FirstOrDefaultAsync(item => item.Id == id && item.UserId == userId, cancellationToken);
        if (entry is null)
        {
            return Results.NotFound();
        }

        if (entry.ReadAt is null)
        {
            entry.ReadAt = clock.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> ReadAllAsync(ICurrentUser user, NotificationsDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } userId)
        {
            return Results.Unauthorized();
        }

        var now = clock.GetUtcNow();
        var updated = await db.UserNotifications
            .Where(entry => entry.UserId == userId && entry.ReadAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(entry => entry.ReadAt, now), cancellationToken);
        return Results.Ok(new ReadAllResponse(updated));
    }
}
