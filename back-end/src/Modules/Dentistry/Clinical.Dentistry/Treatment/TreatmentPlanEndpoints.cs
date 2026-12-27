using Clinical.Audit.Contracts;
using Clinical.Dentistry.Odontogram;
using Clinical.Dentistry.Persistence;
using Clinical.Identity.Contracts;
using Clinical.MedicalRecords.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinical.Dentistry.Treatment;

public static class TreatmentPlanEndpoints
{
    public const string Resource = "treatment-plan";

    private const string UnknownAuthor = "Unknown author";

    public static IEndpointRouteBuilder MapTreatmentPlanEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/dentistry/patients/{patientId:guid}/treatment-plans")
            .WithTags("Dentistry")
            .WithMetadata(new ClinicalResourceMetadata(Resource))
            .AddEndpointFilter<DeniedResponseAuditFilter>();

        group.MapGet("/", ListAsync)
            .RequirePermission(Permissions.DentistryRead)
            .Produces<IReadOnlyList<PlanSummaryResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{planId:guid}", GetAsync)
            .RequirePermission(Permissions.DentistryRead)
            .Produces<PlanResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .RequirePermission(Permissions.DentistryWrite)
            .RequireActiveProfessionalRegistry()
            .Produces<PlanResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{planId:guid}/items", ReplaceItemsAsync)
            .RequirePermission(Permissions.DentistryWrite)
            .RequireActiveProfessionalRegistry()
            .Produces<PlanResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired);

        group.MapPost("/{planId:guid}/activate", ActivateAsync)
            .RequirePermission(Permissions.DentistryWrite)
            .RequireActiveProfessionalRegistry()
            .Produces<PlanResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return routes;
    }

    private static async Task<IResult> ListAsync(
        Guid patientId,
        IClinicalScopeGuard guard,
        DentistryDbContext db,
        IMembershipDirectory members,
        IClinicalAccessRecorder audit,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await guard.AuthorizeAsync(patientId, Resource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var plans = await db.TreatmentPlans.AsNoTracking().Where(p => p.PatientId == patientId).OrderByDescending(p => p.Version).ToListAsync(cancellationToken);
        var items = await ItemsOfAsync(db, plans.Select(p => p.Id).ToList(), cancellationToken);
        var names = await members.FindNamesAsync(scope.TenantId, [.. plans.Select(p => p.AuthorId).Distinct()], cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "read"), cancellationToken);
        return Results.Ok(plans.Select(p => Summary(p, items.GetValueOrDefault(p.Id, []), names)).ToList());
    }

    private static async Task<IResult> GetAsync(
        Guid patientId,
        Guid planId,
        IClinicalScopeGuard guard,
        DentistryDbContext db,
        IMembershipDirectory members,
        IClinicalAccessRecorder audit,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await guard.AuthorizeAsync(patientId, Resource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var plan = await db.TreatmentPlans.AsNoTracking().FirstOrDefaultAsync(p => p.Id == planId && p.PatientId == patientId, cancellationToken);
        if (plan is null)
        {
            return Results.NotFound();
        }

        var response = await ResponseAsync(db, members, scope.TenantId, plan, cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "read"), cancellationToken);
        return Results.Ok(response);
    }

    private static async Task<IResult> CreateAsync(
        Guid patientId,
        CreatePlanRequest? request,
        IClinicalScopeGuard guard,
        DentistryDbContext db,
        IMembershipDirectory members,
        IClinicalAccessRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await guard.AuthorizeAsync(patientId, Resource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        TreatmentPlan? basedOn = null;
        if (request?.BasedOn is { } basedOnId)
        {
            basedOn = await db.TreatmentPlans.AsNoTracking().FirstOrDefaultAsync(p => p.Id == basedOnId && p.PatientId == patientId, cancellationToken);
            if (basedOn is null)
            {
                return Results.NotFound();
            }
        }

        if (await db.TreatmentPlans.AnyAsync(p => p.PatientId == patientId && p.Status == PlanStatuses.Draft, cancellationToken))
        {
            return DraftConflict();
        }

        var latest = await db.TreatmentPlans.Where(p => p.PatientId == patientId).MaxAsync(p => (int?)p.Version, cancellationToken) ?? 0;
        var plan = new TreatmentPlan
        {
            Id = Guid.NewGuid(),
            TenantId = scope.TenantId,
            UnitId = scope.UnitId,
            PatientId = patientId,
            Version = latest + 1,
            Status = PlanStatuses.Draft,
            AuthorId = scope.UserId,
            CreatedAt = clock.GetUtcNow(),
            BasedOnId = basedOn?.Id,
        };
        db.TreatmentPlans.Add(plan);
        if (basedOn is not null)
        {
            var copies = await db.TreatmentPlanItems.AsNoTracking().Where(i => i.PlanId == basedOn.Id).OrderBy(i => i.Stage).ThenBy(i => i.Position).ToListAsync(cancellationToken);
            db.TreatmentPlanItems.AddRange(copies.Select(i => new TreatmentPlanItem
            {
                Id = Guid.NewGuid(),
                TenantId = scope.TenantId,
                PlanId = plan.Id,
                ProcedureId = i.ProcedureId,
                Tooth = i.Tooth,
                Faces = i.Faces,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Stage = i.Stage,
                Position = i.Position,
                Status = i.Status,
                DoneEntryId = i.DoneEntryId,
            }));
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return DraftConflict();
        }

        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "create"), cancellationToken);
        return Results.Created($"/api/dentistry/patients/{patientId}/treatment-plans/{plan.Id}", await ResponseAsync(db, members, scope.TenantId, plan, cancellationToken));
    }

    private static async Task<IResult> ReplaceItemsAsync(
        Guid patientId,
        Guid planId,
        PlanItemsRequest request,
        HttpContext http,
        IClinicalScopeGuard guard,
        DentistryDbContext db,
        IMembershipDirectory members,
        IClinicalAccessRecorder audit,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await guard.AuthorizeAsync(patientId, Resource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var plan = await db.TreatmentPlans.FirstOrDefaultAsync(p => p.Id == planId && p.PatientId == patientId, cancellationToken);
        if (plan is null)
        {
            return Results.NotFound();
        }

        if (plan.AuthorId != scope.UserId)
        {
            await guard.DenyAsync(patientId, Resource, cancellationToken);
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
        }

        if (plan.Status != PlanStatuses.Draft)
        {
            return Conflict("plan-not-draft", "Only a draft can change. Create a new version from this one.");
        }

        if (!TryReadRevision(http, out var revision))
        {
            return Results.Problem(statusCode: StatusCodes.Status428PreconditionRequired, title: "Precondition Required", detail: "Send the plan revision in If-Match.", extensions: new Dictionary<string, object?> { ["code"] = "if-match-required" });
        }

        if (revision != plan.Revision)
        {
            return Conflict("plan-revision-conflict", "The draft changed since you loaded it.");
        }

        var wanted = (request.Items ?? []).Where(i => i.ProcedureId is not null).Select(i => i.ProcedureId!.Value).Distinct().ToList();
        var procedures = await db.Procedures.AsNoTracking().Where(p => p.UnitId == scope.UnitId && p.Active && wanted.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);
        if (PlanItemsValidator.Validate(request, procedures.Keys.ToHashSet()) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var existing = await db.TreatmentPlanItems.Where(i => i.PlanId == plan.Id).ToListAsync(cancellationToken);
        db.TreatmentPlanItems.RemoveRange(existing);
        var position = 0;
        db.TreatmentPlanItems.AddRange(request.Items!.OrderBy(i => i.Stage).Select(item => new TreatmentPlanItem
        {
            Id = Guid.NewGuid(),
            TenantId = scope.TenantId,
            PlanId = plan.Id,
            ProcedureId = item.ProcedureId!.Value,
            Tooth = (short?)item.Tooth,
            Faces = EntryBatchValidator.Normalize(item.Faces),
            Quantity = item.Quantity!.Value,
            UnitPrice = item.UnitPrice ?? procedures[item.ProcedureId.Value].DefaultPrice,
            Stage = (short)item.Stage!.Value,
            Position = (short)++position,
            Status = PlanItemStatuses.Pending,
        }));
        plan.Revision++;
        await db.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "write"), cancellationToken);
        return Results.Ok(await ResponseAsync(db, members, scope.TenantId, plan, cancellationToken));
    }

    private static async Task<IResult> ActivateAsync(
        Guid patientId,
        Guid planId,
        IClinicalScopeGuard guard,
        DentistryDbContext db,
        IMembershipDirectory members,
        IClinicalAccessRecorder audit,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await guard.AuthorizeAsync(patientId, Resource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var plan = await db.TreatmentPlans.FirstOrDefaultAsync(p => p.Id == planId && p.PatientId == patientId, cancellationToken);
        if (plan is null)
        {
            return Results.NotFound();
        }

        if (plan.AuthorId != scope.UserId)
        {
            await guard.DenyAsync(patientId, Resource, cancellationToken);
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
        }

        if (plan.Status != PlanStatuses.Draft)
        {
            return Conflict("plan-not-draft", "Only a draft can be activated.");
        }

        if (!await db.TreatmentPlanItems.AnyAsync(i => i.PlanId == plan.Id, cancellationToken))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["items"] = ["A plan needs at least one item to be activated."] });
        }

        // The partial unique index allows one active plan: supersede the old one first, in its own statement, inside one transaction.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var previous = await db.TreatmentPlans.Where(p => p.PatientId == patientId && p.Status == PlanStatuses.Active).ToListAsync(cancellationToken);
        foreach (var old in previous)
        {
            old.Status = PlanStatuses.Superseded;
        }

        await db.SaveChangesAsync(cancellationToken);
        plan.Status = PlanStatuses.Active;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "write"), cancellationToken);
        return Results.Ok(await ResponseAsync(db, members, scope.TenantId, plan, cancellationToken));
    }

    private static bool TryReadRevision(HttpContext http, out int revision)
    {
        revision = 0;
        var header = http.Request.Headers.IfMatch.ToString().Trim().Trim('"');
        return int.TryParse(header, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out revision);
    }

    private static IResult DraftConflict() => Conflict("draft-exists", "The patient already has an open draft.");

    private static IResult Conflict(string code, string detail) =>
        Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: detail, extensions: new Dictionary<string, object?> { ["code"] = code });

    private static async Task<Dictionary<Guid, List<TreatmentPlanItem>>> ItemsOfAsync(DentistryDbContext db, List<Guid> planIds, CancellationToken cancellationToken)
    {
        if (planIds.Count == 0)
        {
            return [];
        }

        var rows = await db.TreatmentPlanItems.AsNoTracking().Where(i => planIds.Contains(i.PlanId)).OrderBy(i => i.Stage).ThenBy(i => i.Position).ToListAsync(cancellationToken);
        return rows.GroupBy(i => i.PlanId).ToDictionary(g => g.Key, g => g.ToList());
    }

    private static async Task<PlanResponse> ResponseAsync(DentistryDbContext db, IMembershipDirectory members, Guid tenantId, TreatmentPlan plan, CancellationToken cancellationToken)
    {
        var items = (await ItemsOfAsync(db, [plan.Id], cancellationToken)).GetValueOrDefault(plan.Id, []);
        var procedureIds = items.Select(i => i.ProcedureId).Distinct().ToList();
        // Inactive procedures stay readable: old plans keep their lines.
        var procedures = await db.Procedures.AsNoTracking().Where(p => procedureIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);
        var names = await members.FindNamesAsync(tenantId, [plan.AuthorId], cancellationToken);
        return new PlanResponse(
            Summary(plan, items, names),
            [.. items.Select(i => new PlanItemResponse(
                i.Id,
                i.ProcedureId,
                procedures[i.ProcedureId].Code,
                procedures[i.ProcedureId].Name,
                i.Tooth,
                i.Faces,
                i.Quantity,
                i.UnitPrice,
                i.Stage,
                i.Position,
                i.Status,
                i.Quantity * i.UnitPrice))]);
    }

    private static PlanSummaryResponse Summary(TreatmentPlan plan, List<TreatmentPlanItem> items, IReadOnlyDictionary<Guid, string> names) =>
        new(
            plan.Id,
            plan.Version,
            plan.Status,
            plan.AuthorId,
            names.GetValueOrDefault(plan.AuthorId, UnknownAuthor),
            plan.CreatedAt,
            plan.BasedOnId,
            plan.Revision,
            items.Count,
            items.Sum(i => i.Quantity * i.UnitPrice));
}
