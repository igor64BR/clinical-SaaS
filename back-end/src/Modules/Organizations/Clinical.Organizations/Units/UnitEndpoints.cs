using Clinical.Identity.Contracts;
using Clinical.Organizations.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Organizations.Units;

public static class UnitEndpoints
{
    public static IEndpointRouteBuilder MapUnitEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/units").WithTags("Units");

        group.MapGet("/", ListAsync)
            .RequirePermission(Permissions.UnitsRead)
            .Produces<IReadOnlyList<UnitResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id:guid}", GetAsync)
            .RequirePermission(Permissions.UnitsRead)
            .Produces<UnitResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .RequirePermission(Permissions.UnitsManage)
            .Produces<UnitResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPut("/{id:guid}", UpdateAsync)
            .RequirePermission(Permissions.UnitsManage)
            .Produces<UnitResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/deactivate", DeactivateAsync)
            .RequirePermission(Permissions.UnitsManage)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    private static async Task<IResult> ListAsync(
        OrganizationsDbContext db,
        IUserAccess access,
        CancellationToken cancellationToken)
    {
        var query = await VisibleUnitsAsync(db, access, cancellationToken);
        var units = await query.OrderBy(unit => unit.Name).ThenBy(unit => unit.Id).ToListAsync(cancellationToken);
        return Results.Ok(units.Select(ToResponse).ToList());
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        OrganizationsDbContext db,
        IUserAccess access,
        CancellationToken cancellationToken)
    {
        var unit = await (await VisibleUnitsAsync(db, access, cancellationToken)).FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        return unit is null ? Results.NotFound() : Results.Ok(ToResponse(unit));
    }

    private static async Task<IResult> CreateAsync(
        UnitRequest request,
        OrganizationsDbContext db,
        ITenantContext tenant,
        CancellationToken cancellationToken)
    {
        if (UnitRequestValidator.Validate(request) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var unit = new Unit
        {
            Id = Guid.NewGuid(),
            TenantId = tenant.TenantId!.Value,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        Apply(unit, request);
        db.Units.Add(unit);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/units/{unit.Id}", ToResponse(unit));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UnitRequest request,
        OrganizationsDbContext db,
        CancellationToken cancellationToken)
    {
        var unit = await db.Units.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (unit is null)
        {
            return Results.NotFound();
        }

        if (UnitRequestValidator.Validate(request) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        Apply(unit, request);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToResponse(unit));
    }

    private static async Task<IResult> DeactivateAsync(Guid id, OrganizationsDbContext db, CancellationToken cancellationToken)
    {
        var unit = await db.Units.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (unit is null)
        {
            return Results.NotFound();
        }

        unit.IsActive = false;
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    /// <summary>Admin sees every unit of the tenant; other roles only the units where they have a membership.</summary>
    private static async Task<IQueryable<Unit>> VisibleUnitsAsync(
        OrganizationsDbContext db,
        IUserAccess access,
        CancellationToken cancellationToken)
    {
        var permissions = await access.GetPermissionsAsync(cancellationToken);
        if (permissions.Contains(Permissions.UnitsManage))
        {
            return db.Units.AsNoTracking();
        }

        var unitIds = await access.GetAccessibleUnitIdsAsync(cancellationToken);
        return db.Units.AsNoTracking().Where(unit => unitIds.Contains(unit.Id));
    }

    private static void Apply(Unit unit, UnitRequest request)
    {
        unit.Name = request.Name!.Trim();
        unit.Cep = UnitRequestValidator.NormalizeCep(request.Cep)!;
        unit.Street = request.Street!.Trim();
        unit.Number = request.Number!.Trim();
        unit.Complement = string.IsNullOrWhiteSpace(request.Complement) ? null : request.Complement.Trim();
        unit.District = request.District!.Trim();
        unit.City = request.City!.Trim();
        unit.State = request.State!;
        unit.Latitude = request.Latitude;
        unit.Longitude = request.Longitude;
        unit.Phone = string.IsNullOrEmpty(request.Phone) ? null : request.Phone;
        unit.WhatsApp = string.IsNullOrEmpty(request.WhatsApp) ? null : request.WhatsApp;
        unit.TimeZone = request.TimeZone!;
        unit.Specialty = request.Specialty!;
    }

    private static UnitResponse ToResponse(Unit unit) =>
        new(
            unit.Id,
            unit.Name,
            unit.IsActive,
            unit.Cep,
            unit.Street,
            unit.Number,
            unit.Complement,
            unit.District,
            unit.City,
            unit.State,
            unit.Latitude,
            unit.Longitude,
            unit.Phone,
            unit.WhatsApp,
            unit.TimeZone,
            unit.Specialty);
}
