using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Platform;

public sealed record PlatformPage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public sealed record PlatformOrganizationItem(
    Guid Id,
    string Name,
    string LegalName,
    string? Cnpj,
    string Slug,
    string Status,
    DateTimeOffset? SuspendedAt,
    DateTimeOffset CreatedAt,
    int UnitCount,
    int UserCount);

/// <summary>Reason travels in the body, never in the URL or query string.</summary>
public sealed record SupportRequest(string? Reason);

public sealed record SupportUnitItem(Guid Id, string Name, bool IsActive);

public sealed record SupportTeamItem(Guid UserId, string FullName, string Email, Guid UnitId, string Role);

/// <summary>Registry data of an organization for support. Team and units only: never patients, never clinical data.</summary>
public sealed record SupportOrganizationResponse(
    PlatformOrganizationItem Organization,
    IReadOnlyList<SupportUnitItem> Units,
    IReadOnlyList<SupportTeamItem> Team);

public sealed record PlatformAuditItem(
    Guid Id,
    string Kind,
    DateTimeOffset OccurredAt,
    Guid? OrganizationId,
    Guid? ActorUserId,
    string Action,
    string? Reason,
    string Method,
    string Route,
    string Result,
    string? TraceId);

/// <summary>Counts only. No personal data of patients.</summary>
public sealed record PlatformOverviewResponse(
    long ActiveOrganizations,
    long SuspendedOrganizations,
    long ActiveUsers,
    long AppointmentsThisMonth,
    long PaymentsThisMonth);

public static class PlatformEndpoints
{
    public const int MinReasonLength = 10;
    public const int MaxReasonLength = 500;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static IEndpointRouteBuilder MapPlatformEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/platform").WithTags("Platform");

        group.MapGet("/organizations", ListOrganizationsAsync)
            .RequirePermission(Permissions.PlatformOrganizationsRead)
            .AllowWithoutTenant()
            .Produces<PlatformPage<PlatformOrganizationItem>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/organizations/{id:guid}", GetOrganizationAsync)
            .RequirePermission(Permissions.PlatformOrganizationsRead)
            .AllowWithoutTenant()
            .Produces<PlatformOrganizationItem>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/organizations/{id:guid}/support", SupportAsync)
            .RequirePermission(Permissions.PlatformSupportAccess)
            .AllowWithoutTenant()
            .Produces<SupportOrganizationResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/audit", AuditAsync)
            .RequirePermission(Permissions.PlatformAuditRead)
            .AllowWithoutTenant()
            .Produces<PlatformPage<PlatformAuditItem>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/overview", OverviewAsync)
            .RequirePermission(Permissions.PlatformOrganizationsRead)
            .AllowWithoutTenant()
            .Produces<PlatformOverviewResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/indicators", IndicatorsAsync)
            .RequirePermission(Permissions.PlatformOrganizationsRead)
            .AllowWithoutTenant()
            .Produces<PlatformIndicatorsResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    private static async Task<IResult> IndicatorsAsync(
        PlatformIndicatorsService service,
        HttpContext http,
        CancellationToken cancellationToken,
        DateOnly? from = null,
        DateOnly? to = null,
        Guid? organizationId = null)
    {
        if (organizationId is { } target)
        {
            http.SetTarget(target);
        }

        if (PlatformIndicatorsService.Validate(from, to) is { } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var result = await service.ComputeAsync(from!.Value, to!.Value, organizationId, cancellationToken);
        return result is null ? Results.NotFound() : Results.Ok(result);
    }

    private static async Task<IResult> ListOrganizationsAsync(
        PlatformDbContext db,
        CancellationToken cancellationToken,
        string? search = null,
        string? status = null,
        int page = 1,
        int pageSize = DefaultPageSize)
    {
        if (PagingErrors(page, pageSize) is { } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var query = db.Organizations.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(row => row.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{Escape(search.Trim())}%";
            query = query.Where(row =>
                EF.Functions.ILike(row.Name, pattern, "\\")
                || EF.Functions.ILike(row.LegalName, pattern, "\\")
                || EF.Functions.ILike(row.Slug, pattern, "\\")
                || (row.Cnpj != null && EF.Functions.ILike(row.Cnpj, pattern, "\\")));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(row => row.Name).ThenBy(row => row.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return Results.Ok(new PlatformPage<PlatformOrganizationItem>([.. rows.Select(ToItem)], page, pageSize, total));
    }

    private static async Task<IResult> GetOrganizationAsync(Guid id, HttpContext http, PlatformDbContext db, CancellationToken cancellationToken)
    {
        http.SetTarget(id);
        var row = await db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        return row is null ? Results.NotFound() : Results.Ok(ToItem(row));
    }

    private static async Task<IResult> SupportAsync(Guid id, SupportRequest request, HttpContext http, PlatformDbContext db, CancellationToken cancellationToken)
    {
        // Target and reason are audited even when the request is refused.
        http.SetTarget(id);
        var trimmed = request.Reason?.Trim();
        http.SetReason(trimmed);
        if (trimmed is null || trimmed.Length < MinReasonLength || trimmed.Length > MaxReasonLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["reason"] = [$"Reason must have {MinReasonLength} to {MaxReasonLength} characters."],
            });
        }

        var row = await db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (row is null)
        {
            return Results.NotFound();
        }

        var units = await db.SupportUnits.AsNoTracking().Where(u => u.TenantId == id).OrderBy(u => u.Name).ThenBy(u => u.UnitId).ToListAsync(cancellationToken);
        var team = await db.SupportTeam.AsNoTracking().Where(t => t.TenantId == id).OrderBy(t => t.FullName).ThenBy(t => t.UserId).ThenBy(t => t.UnitId).ToListAsync(cancellationToken);
        return Results.Ok(new SupportOrganizationResponse(
            ToItem(row),
            [.. units.Select(u => new SupportUnitItem(u.UnitId, u.Name, u.IsActive))],
            [.. team.Select(t => new SupportTeamItem(t.UserId, t.FullName, t.Email, t.UnitId, t.Role))]));
    }

    private static async Task<IResult> AuditAsync(
        PlatformDbContext db,
        CancellationToken cancellationToken,
        Guid? organizationId = null,
        Guid? actorUserId = null,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        string? kind = null,
        int page = 1,
        int pageSize = DefaultPageSize)
    {
        if (PagingErrors(page, pageSize) is { } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var query = db.AuditEvents.AsNoTracking();
        if (organizationId is { } org)
        {
            query = query.Where(row => row.TenantId == org);
        }

        if (actorUserId is { } actor)
        {
            query = query.Where(row => row.ActorUserId == actor);
        }

        if (from is { } start)
        {
            query = query.Where(row => row.OccurredAt >= start);
        }

        if (to is { } end)
        {
            query = query.Where(row => row.OccurredAt < end);
        }

        if (!string.IsNullOrWhiteSpace(kind))
        {
            query = query.Where(row => row.Kind == kind);
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(row => row.OccurredAt).ThenBy(row => row.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return Results.Ok(new PlatformPage<PlatformAuditItem>(
            [.. rows.Select(row => new PlatformAuditItem(row.Id, row.Kind, row.OccurredAt, row.TenantId, row.ActorUserId, row.Action, row.Reason, row.Method, row.Route, row.Result, row.TraceId))],
            page,
            pageSize,
            total));
    }

    private static async Task<IResult> OverviewAsync(PlatformDbContext db, CancellationToken cancellationToken)
    {
        var row = await db.Overview.AsNoTracking().FirstAsync(cancellationToken);
        return Results.Ok(new PlatformOverviewResponse(row.ActiveOrganizations, row.SuspendedOrganizations, row.ActiveUsers, row.AppointmentsMonth, row.PaymentsMonth));
    }

    private static Dictionary<string, string[]>? PagingErrors(int page, int pageSize) =>
        page >= 1 && pageSize is >= 1 and <= MaxPageSize
            ? null
            : new Dictionary<string, string[]> { ["paging"] = [$"Page must be at least 1 and page size between 1 and {MaxPageSize}."] };

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static PlatformOrganizationItem ToItem(OrganizationRow row) =>
        new(row.Id, row.Name, row.LegalName, row.Cnpj, row.Slug, row.Status, row.SuspendedAt, row.CreatedAt, row.UnitCount, row.UserCount);
}
