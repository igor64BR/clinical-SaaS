using System.Text.RegularExpressions;
using Clinical.Catalog.Contracts;
using Clinical.Dentistry.Persistence;
using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinical.Dentistry.Procedures;

/// <summary>Procedure catalog of the active unit (RF-ODO-11). Not clinical data: no patient, no clinical trail.</summary>
public static partial class ProcedureEndpoints
{
    private const decimal MaxPrice = 9_999_999.99m;

    public static IEndpointRouteBuilder MapProcedureEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/dentistry/procedures").WithTags("Dentistry");

        group.MapGet("/", ListAsync)
            .RequireAnyPermission(Permissions.DentistryRead, Permissions.DentistryCatalogManage)
            .Produces<IReadOnlyList<ProcedureResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/", CreateAsync)
            .RequirePermission(Permissions.DentistryCatalogManage)
            .Produces<ProcedureResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", UpdateAsync)
            .RequirePermission(Permissions.DentistryCatalogManage)
            .Produces<ProcedureResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        routes.MapGet("/api/dentistry/legend", GetLegend)
            .WithTags("Dentistry")
            .RequirePermission(Permissions.DentistryRead)
            .Produces<LegendResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return routes;
    }

    private static IResult GetLegend() =>
        Results.Ok(new LegendResponse(
            DentistryLegend.Conditions,
            DentistryLegend.WholeToothOnly,
            DentistryLegend.Faces,
            Fdi.Permanent,
            Fdi.Deciduous,
            DentistryLegend.IsProvisional));

    private static async Task<IResult> ListAsync(bool? includeInactive, ICurrentUser user, DentistryDbContext db, CancellationToken cancellationToken)
    {
        if (user.UnitId is not { } unitId)
        {
            return Results.NotFound();
        }

        var query = db.Procedures.AsNoTracking().Where(procedure => procedure.UnitId == unitId);
        if (includeInactive != true)
        {
            query = query.Where(procedure => procedure.Active);
        }

        var rows = await query.OrderBy(procedure => procedure.Name).ThenBy(procedure => procedure.Id).ToListAsync(cancellationToken);
        return Results.Ok(rows.Select(ToResponse).ToList());
    }

    private static async Task<IResult> CreateAsync(
        ProcedureCreateRequest request,
        ICurrentUser user,
        DentistryDbContext db,
        ICatalogDirectory catalog,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (user is not { TenantId: { } tenantId, UnitId: { } unitId })
        {
            return Results.NotFound();
        }

        var errors = ValidateFields(request.Name, request.DefaultPrice);
        var code = request.Code?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code) || code.Length > DentistryDbContext.MaxCodeLength || !CodePattern().IsMatch(code))
        {
            errors["code"] = [$"Code is required, up to {DentistryDbContext.MaxCodeLength} letters, digits, dots, dashes or underscores."];
        }

        await ValidateServiceAsync(request.ServiceId, tenantId, catalog, errors, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var procedure = new Procedure
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UnitId = unitId,
            Code = code!,
            Name = request.Name!.Trim(),
            DefaultPrice = request.DefaultPrice!.Value,
            ServiceId = request.ServiceId,
            CreatedAt = clock.GetUtcNow(),
        };
        db.Procedures.Add(procedure);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: "A procedure with this code already exists in the unit.", extensions: new Dictionary<string, object?> { ["code"] = "procedure-code-conflict" });
        }

        return Results.Created($"/api/dentistry/procedures/{procedure.Id}", ToResponse(procedure));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        ProcedureUpdateRequest request,
        ICurrentUser user,
        DentistryDbContext db,
        ICatalogDirectory catalog,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (user is not { TenantId: { } tenantId, UnitId: { } unitId })
        {
            return Results.NotFound();
        }

        var procedure = await db.Procedures.FirstOrDefaultAsync(p => p.Id == id && p.UnitId == unitId, cancellationToken);
        if (procedure is null)
        {
            return Results.NotFound();
        }

        var errors = ValidateFields(request.Name, request.DefaultPrice);
        await ValidateServiceAsync(request.ServiceId, tenantId, catalog, errors, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        procedure.Name = request.Name!.Trim();
        procedure.DefaultPrice = request.DefaultPrice!.Value;
        procedure.ServiceId = request.ServiceId;
        procedure.Active = request.Active ?? procedure.Active;
        procedure.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToResponse(procedure));
    }

    private static Dictionary<string, string[]> ValidateFields(string? name, decimal? price)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > DentistryDbContext.MaxNameLength)
        {
            errors["name"] = [$"Name is required, up to {DentistryDbContext.MaxNameLength} characters."];
        }

        if (price is null or < 0 or > MaxPrice)
        {
            errors["defaultPrice"] = [$"Price must be between 0 and {MaxPrice}."];
        }

        return errors;
    }

    private static async Task ValidateServiceAsync(Guid? serviceId, Guid tenantId, ICatalogDirectory catalog, Dictionary<string, string[]> errors, CancellationToken cancellationToken)
    {
        if (serviceId is { } id && await catalog.FindActiveServiceAsync(tenantId, id, cancellationToken) is null)
        {
            errors["serviceId"] = ["Not an active service of the catalog."];
        }
    }

    private static ProcedureResponse ToResponse(Procedure p) => new(p.Id, p.Code, p.Name, p.DefaultPrice, p.ServiceId, p.Active);

    [GeneratedRegex("^[A-Z0-9._-]+$")]
    private static partial Regex CodePattern();
}
