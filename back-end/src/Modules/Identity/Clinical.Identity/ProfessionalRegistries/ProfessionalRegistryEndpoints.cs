using System.Text.RegularExpressions;
using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinical.Identity.ProfessionalRegistries;

/// <summary>RF-IAM-14: the unit admin registers, validates and inactivates the CRO/UF of the clinicians of the active unit.</summary>
internal static partial class ProfessionalRegistryEndpoints
{
    private static readonly HashSet<string> Ufs = new(StringComparer.Ordinal)
    {
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA", "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO",
    };

    public static IEndpointRouteBuilder MapProfessionalRegistryEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/professional-registries").WithTags("ProfessionalRegistries");

        group.MapGet("/", ListAsync).RequirePermission(Permissions.ProfessionalRegistriesManage)
            .Produces<IReadOnlyList<ProfessionalRegistryMemberResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);
        group.MapGet("/{userId:guid}", GetAsync).RequirePermission(Permissions.ProfessionalRegistriesManage)
            .Produces<ProfessionalRegistryMemberResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("/{userId:guid}", SaveAsync).RequirePermission(Permissions.ProfessionalRegistriesManage)
            .Produces<ProfessionalRegistryMemberResponse>().ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/{userId:guid}/validate", ValidateAsync).RequirePermission(Permissions.ProfessionalRegistriesManage)
            .Produces<ProfessionalRegistryMemberResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("/{userId:guid}/inactivate", InactivateAsync).RequirePermission(Permissions.ProfessionalRegistriesManage)
            .Produces<ProfessionalRegistryMemberResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        return routes;
    }

    [GeneratedRegex(@"^\d{1,10}$")]
    private static partial Regex NumberPattern();

    private static async Task<IResult> ListAsync(IdentityDbContext db, ICurrentUser current, CancellationToken cancellationToken)
    {
        var tenantId = current.TenantId!.Value;
        var unitId = current.UnitId!.Value;
        var rows = await db.UnitMemberships.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.UnitId == unitId && m.Role == TeamRole.Clinician)
            .Join(db.Users, m => m.UserId, u => u.Id, (m, u) => new { u.Id, u.FullName })
            .Distinct()
            .OrderBy(x => x.FullName).ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
        var ids = rows.Select(r => r.Id).ToList();
        var registries = await db.ProfessionalRegistries.AsNoTracking()
            .Where(r => r.TenantId == tenantId && ids.Contains(r.UserId))
            .ToDictionaryAsync(r => r.UserId, cancellationToken);
        return Results.Ok(rows.Select(r => ToResponse(r.Id, r.FullName, registries.GetValueOrDefault(r.Id))).ToList());
    }

    private static async Task<IResult> GetAsync(Guid userId, IdentityDbContext db, ICurrentUser current, CancellationToken cancellationToken)
    {
        var name = await ClinicianNameAsync(db, current, userId, cancellationToken);
        if (name is null)
        {
            return Results.NotFound();
        }

        var registry = await db.ProfessionalRegistries.AsNoTracking().FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken);
        return Results.Ok(ToResponse(userId, name, registry));
    }

    private static async Task<IResult> SaveAsync(
        Guid userId,
        SaveProfessionalRegistryRequest request,
        IdentityDbContext db,
        ICurrentUser current,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var number = request.Number?.Trim() ?? string.Empty;
        var uf = request.Uf?.Trim().ToUpperInvariant() ?? string.Empty;
        var errors = new Dictionary<string, string[]>();
        if (!NumberPattern().IsMatch(number))
        {
            errors["number"] = ["Number must have 1 to 10 digits."];
        }

        if (!Ufs.Contains(uf))
        {
            errors["uf"] = ["UF must be a Brazilian state code."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var name = await ClinicianNameAsync(db, current, userId, cancellationToken);
        if (name is null)
        {
            return Results.NotFound();
        }

        var tenantId = current.TenantId!.Value;
        var now = clock.GetUtcNow();
        var registry = await db.ProfessionalRegistries.FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken);
        if (registry is null)
        {
            registry = new ProfessionalRegistry
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId,
                UserId = userId,
                Number = number,
                Uf = uf,
                Status = RegistryStatus.Pending,
                CreatedAt = now,
                UpdatedAt = now,
            };
            db.ProfessionalRegistries.Add(registry);
        }
        else if (registry.Number != number || registry.Uf != uf)
        {
            // A changed number or UF is a new claim: it needs a new validation, even when it was active.
            registry.Number = number;
            registry.Uf = uf;
            registry.Status = RegistryStatus.Pending;
            registry.ValidatedBy = null;
            registry.ValidatedAt = null;
            registry.UpdatedAt = now;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Registry was saved by someone else, retry.");
        }

        return Results.Ok(ToResponse(userId, name, registry));
    }

    private static async Task<IResult> ValidateAsync(Guid userId, IdentityDbContext db, ICurrentUser current, TimeProvider clock, CancellationToken cancellationToken)
    {
        var name = await ClinicianNameAsync(db, current, userId, cancellationToken);
        if (name is null)
        {
            return Results.NotFound();
        }

        var registry = await db.ProfessionalRegistries.FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken);
        if (registry is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Register the CRO and UF before validating.");
        }

        if (registry.Status != RegistryStatus.Active)
        {
            var now = clock.GetUtcNow();
            registry.Status = RegistryStatus.Active;
            registry.ValidatedBy = current.UserId;
            registry.ValidatedAt = now;
            registry.InactivatedBy = null;
            registry.InactivatedAt = null;
            registry.UpdatedAt = now;
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(ToResponse(userId, name, registry));
    }

    private static async Task<IResult> InactivateAsync(Guid userId, IdentityDbContext db, ICurrentUser current, TimeProvider clock, CancellationToken cancellationToken)
    {
        var name = await ClinicianNameAsync(db, current, userId, cancellationToken);
        if (name is null)
        {
            return Results.NotFound();
        }

        var registry = await db.ProfessionalRegistries.FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken);
        if (registry is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "There is no registry to inactivate.");
        }

        if (registry.Status != RegistryStatus.Inactive)
        {
            var now = clock.GetUtcNow();
            registry.Status = RegistryStatus.Inactive;
            registry.InactivatedBy = current.UserId;
            registry.InactivatedAt = now;
            registry.UpdatedAt = now;
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(ToResponse(userId, name, registry));
    }

    /// <summary>Display name when the user is a clinician of the active unit of this tenant; null otherwise (RLS hides other tenants).</summary>
    private static Task<string?> ClinicianNameAsync(IdentityDbContext db, ICurrentUser current, Guid userId, CancellationToken cancellationToken)
    {
        var tenantId = current.TenantId!.Value;
        var unitId = current.UnitId!.Value;
        return db.UnitMemberships.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.UnitId == unitId && m.UserId == userId && m.Role == TeamRole.Clinician)
            .Join(db.Users, m => m.UserId, u => u.Id, (m, u) => u.FullName)
            .Cast<string?>()
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static ProfessionalRegistryMemberResponse ToResponse(Guid userId, string fullName, ProfessionalRegistry? registry) =>
        new(
            userId,
            fullName,
            "clinician",
            registry?.Council ?? ProfessionalRegistry.DefaultCouncil,
            registry?.Number,
            registry?.Uf,
            registry?.Status ?? RegistryStatus.Pending,
            registry?.ValidatedAt,
            registry?.InactivatedAt,
            registry?.UpdatedAt);
}
