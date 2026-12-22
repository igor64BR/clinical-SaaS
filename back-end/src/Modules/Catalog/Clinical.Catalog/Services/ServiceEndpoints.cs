using Clinical.Catalog.Persistence;
using Clinical.Identity.Contracts;
using Clinical.Organizations.Contracts;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinical.Catalog.Services;

public static class ServiceEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/catalog/services").WithTags("Catalog");

        group.MapGet("/", ListAsync)
            .RequirePermission(Permissions.CatalogRead)
            .Produces<IReadOnlyList<ServiceResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id:guid}", GetAsync)
            .RequirePermission(Permissions.CatalogRead)
            .Produces<ServiceResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .RequirePermission(Permissions.CatalogManage)
            .Produces<ServiceResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", UpdateAsync)
            .RequirePermission(Permissions.CatalogManage)
            .Produces<ServiceResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/deactivate", (Guid id, CatalogDbContext db, TimeProvider clock, CancellationToken ct) => SetActiveAsync(id, false, db, clock, ct))
            .RequirePermission(Permissions.CatalogManage)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/activate", (Guid id, CatalogDbContext db, TimeProvider clock, CancellationToken ct) => SetActiveAsync(id, true, db, clock, ct))
            .RequirePermission(Permissions.CatalogManage)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id:guid}/clinicians", SetCliniciansAsync)
            .RequirePermission(Permissions.CatalogManage)
            .Produces<ServiceResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return routes;
    }

    private static async Task<IResult> ListAsync(
        bool? includeInactive,
        Guid? unitId,
        CatalogDbContext db,
        CancellationToken cancellationToken)
    {
        var query = db.Services.AsNoTracking();
        if (includeInactive != true)
        {
            query = query.Where(service => service.IsActive);
        }

        if (unitId is { } unit)
        {
            query = query.Where(service => db.ServiceClinicians.Any(link => link.ServiceId == service.Id && link.UnitId == unit));
        }

        var services = await query.OrderBy(service => service.Name).ThenBy(service => service.Id).ToListAsync(cancellationToken);
        return Results.Ok(await ToResponsesAsync(db, services, cancellationToken));
    }

    private static async Task<IResult> GetAsync(Guid id, CatalogDbContext db, CancellationToken cancellationToken)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        return service is null ? Results.NotFound() : Results.Ok((await ToResponsesAsync(db, [service], cancellationToken))[0]);
    }

    private static async Task<IResult> CreateAsync(
        ServiceRequest request,
        CatalogDbContext db,
        ITenantContext tenant,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (ServiceRequestValidator.Validate(request) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var service = new Service
        {
            Id = Guid.NewGuid(),
            TenantId = tenant.TenantId!.Value,
            CreatedAt = clock.GetUtcNow(),
        };
        Apply(service, request);
        db.Services.Add(service);
        if (await TrySaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return Results.Created($"/api/catalog/services/{service.Id}", ToResponse(service, []));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        ServiceRequest request,
        CatalogDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (service is null)
        {
            return Results.NotFound();
        }

        if (ServiceRequestValidator.Validate(request) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        Apply(service, request);
        service.UpdatedAt = clock.GetUtcNow();
        if (await TrySaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return Results.Ok((await ToResponsesAsync(db, [service], cancellationToken))[0]);
    }

    private static async Task<IResult> SetActiveAsync(Guid id, bool active, CatalogDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (service is null)
        {
            return Results.NotFound();
        }

        service.IsActive = active;
        service.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> SetCliniciansAsync(
        Guid id,
        ClinicianSetRequest request,
        CatalogDbContext db,
        ITenantContext tenant,
        IUnitDirectory units,
        CancellationToken cancellationToken)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (service is null)
        {
            return Results.NotFound();
        }

        if (ServiceRequestValidator.Validate(request) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var tenantId = tenant.TenantId!.Value;
        var unitId = request.UnitId!.Value;
        var found = await units.FindUnitsAsync(tenantId, [unitId], cancellationToken);
        if (found.Count == 0 || !found[0].IsActive)
        {
            return Results.NotFound();
        }

        var wanted = request.ClinicianIds!.ToHashSet();
        var current = await db.ServiceClinicians.Where(link => link.ServiceId == id && link.UnitId == unitId).ToListAsync(cancellationToken);
        db.ServiceClinicians.RemoveRange(current.Where(link => !wanted.Contains(link.ClinicianUserId)));
        var existing = current.Select(link => link.ClinicianUserId).ToHashSet();
        db.ServiceClinicians.AddRange(wanted.Where(clinician => !existing.Contains(clinician)).Select(clinician => new ServiceClinician
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ServiceId = id,
            UnitId = unitId,
            ClinicianUserId = clinician,
        }));
        if (await TrySaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return Results.Ok((await ToResponsesAsync(db, [service], cancellationToken))[0]);
    }

    private static void Apply(Service service, ServiceRequest request)
    {
        service.Name = request.Name!.Trim();
        service.NameKey = ServiceRequestValidator.KeyOf(request.Name!);
        service.DurationMinutes = request.DurationMinutes!.Value;
        service.Price = request.Price!.Value;
    }

    /// <summary>Unique violation (duplicate name or concurrent enablement) becomes 409; anything else is a real error.</summary>
    private static async Task<IResult?> TrySaveAsync(CatalogDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: "A service with this name already exists, or the change collided with another one.");
        }
    }

    private static async Task<IReadOnlyList<ServiceResponse>> ToResponsesAsync(
        CatalogDbContext db,
        IReadOnlyList<Service> services,
        CancellationToken cancellationToken)
    {
        var ids = services.Select(service => service.Id).ToList();
        var links = await db.ServiceClinicians.AsNoTracking()
            .Where(link => ids.Contains(link.ServiceId))
            .ToListAsync(cancellationToken);
        var byService = links.ToLookup(link => link.ServiceId);
        return services.Select(service => ToResponse(service, byService[service.Id])).ToList();
    }

    private static ServiceResponse ToResponse(Service service, IEnumerable<ServiceClinician> links) =>
        new(
            service.Id,
            service.Name,
            service.DurationMinutes,
            service.Price,
            service.IsActive,
            links.GroupBy(link => link.UnitId)
                .OrderBy(group => group.Key)
                .Select(group => new UnitClinicians(group.Key, group.Select(link => link.ClinicianUserId).Order().ToList()))
                .ToList());
}
