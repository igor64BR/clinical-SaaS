using Clinical.Identity.Authorization;
using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Clinical.Organizations.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Identity.Endpoints;

internal static class MeEndpoints
{
    public static IEndpointRouteBuilder MapMeEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/me").WithTags("Me");

        group.MapGet("/organizations", OrganizationsAsync)
            .RequirePermission(Permissions.Authenticated)
            .AllowWithoutTenant()
            .Produces<IReadOnlyList<OrganizationDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/context", ContextAsync)
            .RequirePermission(Permissions.Authenticated)
            .AllowWithoutTenant()
            .Produces<MeContextResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return routes;
    }

    private static async Task<IResult> OrganizationsAsync(
        HttpContext http,
        IdentityDbContext db,
        IUnitDirectory units,
        CancellationToken cancellationToken)
    {
        var userId = http.User.UserId()!.Value;
        var tenantIds = await db.UnitMemberships.AsNoTracking()
            .Where(m => m.UserId == userId)
            .Select(m => m.TenantId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var organizations = await units.FindOrganizationsAsync(tenantIds, cancellationToken);
        return Results.Ok(organizations.Select(o => new OrganizationDto(o.Id, o.Name, o.Slug)).OrderBy(o => o.Name).ToList());
    }

    private static async Task<IResult> ContextAsync(
        HttpContext http,
        UserManager<AppUser> users,
        IdentityDbContext db,
        IUnitDirectory units,
        CancellationToken cancellationToken)
    {
        var userId = http.User.UserId()!.Value;
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid credentials");
        }

        var userDto = new UserDto(user.Id, user.FullName, user.Email ?? string.Empty);
        var tenantId = http.User.TenantId();
        var unitId = http.User.UnitId();
        var accountKind = await AccountKindOfAsync(db, user, cancellationToken);
        if (tenantId is null)
        {
            return Results.Ok(new MeContextResponse(userDto, null, null, [], [], [], accountKind));
        }

        var memberships = await db.UnitMemberships.AsNoTracking()
            .Where(m => m.UserId == userId && m.TenantId == tenantId)
            .Select(m => new { m.UnitId, m.Role })
            .ToListAsync(cancellationToken);
        var unitSummaries = await units.FindUnitsAsync(tenantId.Value, [.. memberships.Select(m => m.UnitId).Distinct()], cancellationToken);
        var organizations = await units.FindOrganizationsAsync([tenantId.Value], cancellationToken);
        var organization = organizations.Count > 0 ? organizations[0] : null;
        var roles = memberships.Where(m => m.UnitId == unitId).Select(m => m.Role).Distinct().Order().ToList();
        var active = unitSummaries.FirstOrDefault(unit => unit.Id == unitId);

        return Results.Ok(new MeContextResponse(
            userDto,
            organization is null ? null : new OrganizationDto(organization.Id, organization.Name, organization.Slug),
            active is null || roles.Count == 0 ? null : new ContextUnitDto(active.Id, active.Name, active.IsActive),
            [.. unitSummaries.OrderBy(unit => unit.Name, StringComparer.Ordinal).Select(unit => new ContextUnitDto(unit.Id, unit.Name, unit.IsActive))],
            [.. roles.Select(role => role.ToString().ToLowerInvariant())],
            [.. RolePermissionMap.For(roles).Order(StringComparer.Ordinal)],
            accountKind));
    }

    private static async Task<AccountKind> AccountKindOfAsync(IdentityDbContext db, AppUser user, CancellationToken cancellationToken)
    {
        if (user.IsPlatformAdmin)
        {
            return AccountKind.Platform;
        }

        var hasMembership = await db.UnitMemberships.AsNoTracking().AnyAsync(m => m.UserId == user.Id, cancellationToken);
        return hasMembership ? AccountKind.Team : AccountKind.Patient;
    }
}
