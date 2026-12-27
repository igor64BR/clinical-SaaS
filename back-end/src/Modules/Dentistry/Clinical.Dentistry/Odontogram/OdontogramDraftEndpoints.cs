using System.Globalization;
using System.Text.Json;
using Clinical.Audit.Contracts;
using Clinical.Dentistry.Persistence;
using Clinical.Identity.Contracts;
using Clinical.MedicalRecords.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinical.Dentistry.Odontogram;

/// <summary>
/// Server-side draft of the pending marks (change add-odontogram-void-and-draft). One draft per author and patient,
/// optimistic concurrency by <c>If-Match</c>, 7 days of life since the last save.
/// </summary>
public static class OdontogramDraftEndpoints
{
    public const string Resource = "odontogram-draft";

    public static readonly TimeSpan TimeToLive = TimeSpan.FromDays(7);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapOdontogramDraftEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/dentistry/patients/{patientId:guid}/odontogram/draft")
            .WithTags("Dentistry")
            .WithMetadata(new ClinicalResourceMetadata(Resource))
            .AddEndpointFilter<DeniedResponseAuditFilter>();

        group.MapGet("/", GetAsync)
            .RequirePermission(Permissions.DentistryWrite)
            .Produces<DraftResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/", PutAsync)
            .RequirePermission(Permissions.DentistryWrite)
            .RequireActiveProfessionalRegistry()
            .Produces<DraftResponse>()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        group.MapDelete("/", DeleteAsync)
            .RequirePermission(Permissions.DentistryWrite)
            .RequireActiveProfessionalRegistry()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    private static async Task<IResult> GetAsync(
        Guid patientId,
        IClinicalScopeGuard guard,
        DentistryDbContext db,
        IClinicalAccessRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await guard.AuthorizeAsync(patientId, Resource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var draft = await db.OdontogramDrafts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.PatientId == patientId && d.AuthorId == scope.UserId, cancellationToken);
        if (draft is null)
        {
            return Results.NotFound();
        }

        if (draft.ExpiresAt <= clock.GetUtcNow())
        {
            await db.OdontogramDrafts.Where(d => d.Id == draft.Id).ExecuteDeleteAsync(cancellationToken);
            return Results.NotFound();
        }

        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "read"), cancellationToken);
        return Results.Ok(ToResponse(draft));
    }

    private static async Task<IResult> PutAsync(
        Guid patientId,
        DraftRequest request,
        HttpContext http,
        IClinicalScopeGuard guard,
        DentistryDbContext db,
        IClinicalAccessRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await guard.AuthorizeAsync(patientId, Resource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var now = Truncate(clock.GetUtcNow());
        var items = request.Items ?? [];
        if (items.Count > 0)
        {
            var errors = await ValidateAsync(db, scope.UnitId, patientId, items, cancellationToken);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }
        }

        // Expired drafts of the tenant are swept on every save (RLS scopes the delete to the tenant).
        await db.OdontogramDrafts.Where(d => d.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);
        var existing = await db.OdontogramDrafts.FirstOrDefaultAsync(d => d.PatientId == patientId && d.AuthorId == scope.UserId, cancellationToken);
        var hasHeader = http.Request.Headers.ContainsKey("If-Match");
        var expected = ReadVersion(http);
        if (hasHeader != (existing is not null) || (existing is not null && existing.Version != expected))
        {
            return PreconditionFailed(existing?.Version);
        }

        if (items.Count == 0)
        {
            if (existing is not null)
            {
                db.OdontogramDrafts.Remove(existing);
                if (!await TrySaveAsync(db, cancellationToken))
                {
                    return PreconditionFailed(null);
                }

                await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "delete"), cancellationToken);
            }

            return Results.NoContent();
        }

        var draft = existing ?? new OdontogramDraft
        {
            Id = Guid.NewGuid(),
            TenantId = scope.TenantId,
            UnitId = scope.UnitId,
            PatientId = patientId,
            AuthorId = scope.UserId,
        };
        draft.Items = JsonSerializer.Serialize(items, Json);
        draft.Version = (existing?.Version ?? 0) + 1;
        draft.UpdatedAt = now;
        draft.ExpiresAt = now + TimeToLive;
        if (existing is null)
        {
            db.OdontogramDrafts.Add(draft);
        }

        if (!await TrySaveAsync(db, cancellationToken))
        {
            return PreconditionFailed(null);
        }

        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "write"), cancellationToken);
        return Results.Ok(ToResponse(draft));
    }

    private static async Task<IResult> DeleteAsync(
        Guid patientId,
        IClinicalScopeGuard guard,
        DentistryDbContext db,
        IClinicalAccessRecorder audit,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await guard.AuthorizeAsync(patientId, Resource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var removed = await db.OdontogramDrafts.Where(d => d.PatientId == patientId && d.AuthorId == scope.UserId).ExecuteDeleteAsync(cancellationToken);
        if (removed > 0)
        {
            await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "delete"), cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<Dictionary<string, string[]>> ValidateAsync(
        DentistryDbContext db, Guid unitId, Guid patientId, IReadOnlyList<EntryItemRequest> items, CancellationToken cancellationToken)
    {
        var wanted = items.Where(i => i.ProcedureId is not null).Select(i => i.ProcedureId!.Value).Distinct().ToList();
        var procedures = await db.Procedures.AsNoTracking()
            .Where(p => p.UnitId == unitId && p.Active && wanted.Contains(p.Id))
            .Select(p => p.Id).ToListAsync(cancellationToken);
        var wantedPlanItems = items.Where(i => i.PlanItemId is not null).Select(i => i.PlanItemId!.Value).Distinct().ToList();
        var planItems = wantedPlanItems.Count == 0
            ? []
            : await (
                from item in db.TreatmentPlanItems.AsNoTracking()
                join plan in db.TreatmentPlans.AsNoTracking() on item.PlanId equals plan.Id
                where plan.PatientId == patientId && plan.Status == PlanStatuses.Active && item.Status == PlanItemStatuses.Pending && wantedPlanItems.Contains(item.Id)
                select new { item.Id, item.ProcedureId, item.Tooth })
                .ToDictionaryAsync(item => item.Id, item => new EntryBatchValidator.PendingPlanItem(item.ProcedureId, item.Tooth), cancellationToken);
        return EntryBatchValidator.ValidateItems(items, procedures.ToHashSet(), planItems);
    }

    /// <summary>False when another writer got there first (stale version, or a concurrent create hit the unique index).</summary>
    private static async Task<bool> TrySaveAsync(DentistryDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    private static int ReadVersion(HttpContext http) =>
        int.TryParse(http.Request.Headers.IfMatch.ToString().Trim().Trim('"'), NumberStyles.None, CultureInfo.InvariantCulture, out var version) ? version : -1;

    private static IResult PreconditionFailed(int? currentVersion) =>
        Results.Problem(
            statusCode: StatusCodes.Status412PreconditionFailed,
            title: "Precondition Failed",
            detail: "The draft changed since you loaded it. Reload it.",
            extensions: new Dictionary<string, object?> { ["code"] = "draft-version-mismatch", ["currentVersion"] = currentVersion });

    private static DraftResponse ToResponse(OdontogramDraft draft) =>
        new(JsonSerializer.Deserialize<List<EntryItemRequest>>(draft.Items, Json) ?? [], draft.Version, draft.UpdatedAt);

    private static DateTimeOffset Truncate(DateTimeOffset value) => new(value.UtcTicks - (value.UtcTicks % 10), TimeSpan.Zero);
}
