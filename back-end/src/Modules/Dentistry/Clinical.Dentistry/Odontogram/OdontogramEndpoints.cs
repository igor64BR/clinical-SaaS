using System.Globalization;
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

public static class OdontogramEndpoints
{
    public const string Resource = "odontogram";

    public const int MinReasonLength = 5;
    private const string UnknownAuthor = "Unknown author";
    private const string Permanent = "permanent";
    private const string Deciduous = "deciduous";

    public static IEndpointRouteBuilder MapOdontogramEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/dentistry/patients/{patientId:guid}/odontogram")
            .WithTags("Dentistry")
            .WithMetadata(new ClinicalResourceMetadata(Resource))
            .AddEndpointFilter<DeniedResponseAuditFilter>();

        group.MapGet("/", GetAsync)
            .RequirePermission(Permissions.DentistryRead)
            .Produces<OdontogramResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/teeth/{tooth:int}/history", HistoryAsync)
            .RequirePermission(Permissions.DentistryRead)
            .Produces<ToothHistoryResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/entries", CreateEntriesAsync)
            .RequirePermission(Permissions.DentistryWrite)
            .RequireActiveProfessionalRegistry()
            .Produces<IReadOnlyList<EntryResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/entries/{entryId:guid}/void", VoidAsync)
            .RequirePermission(Permissions.DentistryWrite)
            .RequireActiveProfessionalRegistry()
            .Produces<EntryResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return routes;
    }

    private static async Task<IResult> GetAsync(
        Guid patientId,
        string? at,
        string? dentition,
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

        var errors = new Dictionary<string, string[]>();
        var kind = (dentition ?? Permanent).ToLowerInvariant();
        if (kind is not (Permanent or Deciduous))
        {
            errors["dentition"] = ["Dentition must be permanent or deciduous."];
        }

        var moment = ParseMoment(at, clock);
        if (moment is null)
        {
            errors["at"] = ["Use an ISO date (2026-03-05, end of that day) or a timestamp."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var entries = await db.OdontogramEntries.AsNoTracking()
            .Where(e => e.PatientId == patientId && e.RecordedAt <= moment!.Value)
            .OrderBy(e => e.RecordedAt).ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);
        var voided = entries.Where(e => e.VoidsEntryId is not null).Select(e => e.VoidsEntryId!.Value).ToHashSet();
        var inDentition = kind == Permanent ? (Func<int, bool>)Fdi.IsPermanent : Fdi.IsDeciduous;
        var live = entries.Where(e => e.VoidsEntryId is null && !voided.Contains(e.Id) && inDentition(e.Tooth)).ToList();
        var names = await members.FindNamesAsync(scope.TenantId, [.. live.Select(e => e.AuthorId).Distinct()], cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "read"), cancellationToken);

        var teeth = live.GroupBy(e => (int)e.Tooth).OrderBy(g => g.Key)
            .Select(g => new ToothResponse(g.Key, [.. g.Select(e => ToResponse(e, names, voided: false))]))
            .ToList();
        var planned = string.IsNullOrWhiteSpace(at) ? await PlannedAsync(db, patientId, inDentition, cancellationToken) : [];
        return Results.Ok(new OdontogramResponse(moment!.Value, kind, teeth, planned));
    }

    /// <summary>Pending items of the active plan with a tooth, as planned marks. No ledger entry backs them.</summary>
    private static async Task<List<PlannedMark>> PlannedAsync(DentistryDbContext db, Guid patientId, Func<int, bool> inDentition, CancellationToken cancellationToken)
    {
        var rows = await (
            from item in db.TreatmentPlanItems.AsNoTracking()
            join plan in db.TreatmentPlans.AsNoTracking() on item.PlanId equals plan.Id
            join procedure in db.Procedures.AsNoTracking() on item.ProcedureId equals procedure.Id
            where plan.PatientId == patientId && plan.Status == PlanStatuses.Active && item.Status == PlanItemStatuses.Pending && item.Tooth != null
            orderby item.Stage, item.Position
            select new { item.Id, Tooth = item.Tooth!.Value, item.Faces, item.ProcedureId, procedure.Code })
            .ToListAsync(cancellationToken);
        return [.. rows.Where(row => inDentition(row.Tooth)).Select(row => new PlannedMark(row.Id, row.Tooth, row.Faces, row.ProcedureId, row.Code))];
    }

    private static async Task<IResult> HistoryAsync(
        Guid patientId,
        int tooth,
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

        if (!Fdi.IsValid(tooth))
        {
            return Results.ValidationProblem(EntryBatchValidator.ValidateTooth(tooth, null, "route"));
        }

        var entries = await db.OdontogramEntries.AsNoTracking()
            .Where(e => e.PatientId == patientId && e.Tooth == tooth)
            .OrderBy(e => e.RecordedAt).ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);
        var voided = entries.Where(e => e.VoidsEntryId is not null).Select(e => e.VoidsEntryId!.Value).ToHashSet();
        var names = await members.FindNamesAsync(scope.TenantId, [.. entries.Select(e => e.AuthorId).Distinct()], cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "read"), cancellationToken);
        return Results.Ok(new ToothHistoryResponse(tooth, [.. entries.Select(e => ToResponse(e, names, voided.Contains(e.Id)))]));
    }

    private static async Task<IResult> CreateEntriesAsync(
        Guid patientId,
        EntryBatchRequest request,
        IClinicalScopeGuard guard,
        DentistryDbContext db,
        IEvolutionDirectory evolutions,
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

        var wanted = (request.Items ?? []).Where(i => i.ProcedureId is not null).Select(i => i.ProcedureId!.Value).Distinct().ToList();
        var procedures = await db.Procedures.AsNoTracking()
            .Where(p => p.UnitId == scope.UnitId && p.Active && wanted.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
        var wantedPlanItems = (request.Items ?? []).Where(i => i.PlanItemId is not null).Select(i => i.PlanItemId!.Value).Distinct().ToList();
        Dictionary<Guid, TreatmentPlanItem> planItems = wantedPlanItems.Count == 0
            ? []
            : await (
                from item in db.TreatmentPlanItems
                join plan in db.TreatmentPlans on item.PlanId equals plan.Id
                where plan.PatientId == patientId && plan.Status == PlanStatuses.Active && item.Status == PlanItemStatuses.Pending && wantedPlanItems.Contains(item.Id)
                select item)
                .ToDictionaryAsync(item => item.Id, cancellationToken);
        var errors = EntryBatchValidator.Validate(
            request,
            procedures.Keys.ToHashSet(),
            planItems.ToDictionary(pair => pair.Key, pair => new EntryBatchValidator.PendingPlanItem(pair.Value.ProcedureId, pair.Value.Tooth)));
        if (!errors.ContainsKey("evolutionId") && !await evolutions.BelongsToAsync(scope.TenantId, request.EvolutionId!.Value, patientId, scope.UserId, cancellationToken))
        {
            errors["evolutionId"] = ["Not an evolution of this patient written by you."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var now = Truncate(clock.GetUtcNow());
        var rows = request.Items!.Select(item => new OdontogramEntry
        {
            Id = Guid.NewGuid(),
            TenantId = scope.TenantId,
            UnitId = scope.UnitId,
            PatientId = patientId,
            Tooth = (short)item.Tooth!.Value,
            Faces = EntryBatchValidator.Normalize(item.Faces),
            Kind = item.Kind!,
            Code = item.Kind == EntryKinds.Condition ? item.Code! : procedures[item.ProcedureId!.Value].Code,
            Status = item.Kind == EntryKinds.Procedure ? item.Status : null,
            ProcedureId = item.ProcedureId,
            PlanItemId = item.PlanItemId,
            EvolutionId = request.EvolutionId!.Value,
            AuthorId = scope.UserId,
            RecordedAt = now,
        }).ToList();
        db.OdontogramEntries.AddRange(rows);
        foreach (var row in rows.Where(row => row.PlanItemId is not null))
        {
            // Same SaveChanges, so the entry and the baixa of the plan item are one transaction.
            var planItem = planItems[row.PlanItemId!.Value];
            planItem.Status = PlanItemStatuses.Done;
            planItem.DoneEntryId = row.Id;
        }

        // The author's draft goes away in the same SaveChanges (one transaction) as the entries it became.
        var draft = await db.OdontogramDrafts.FirstOrDefaultAsync(d => d.PatientId == patientId && d.AuthorId == scope.UserId, cancellationToken);
        if (draft is not null)
        {
            db.OdontogramDrafts.Remove(draft);
        }

        await db.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "create"), cancellationToken);
        var names = await members.FindNamesAsync(scope.TenantId, [scope.UserId], cancellationToken);
        return Results.Created($"/api/dentistry/patients/{patientId}/odontogram", rows.Select(e => ToResponse(e, names, voided: false)).ToList());
    }

    private static async Task<IResult> VoidAsync(
        Guid patientId,
        Guid entryId,
        VoidRequest request,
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

        var original = await db.OdontogramEntries.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == entryId && e.PatientId == patientId && e.VoidsEntryId == null, cancellationToken);
        if (original is null)
        {
            return Results.NotFound();
        }

        if (original.AuthorId != scope.UserId)
        {
            await guard.DenyAsync(patientId, Resource, cancellationToken);
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
        }

        var reason = request.Reason?.Trim();
        if (reason is null || reason.Length < MinReasonLength || reason.Length > DentistryDbContext.MaxReasonLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["reason"] = [$"Reason is required, {MinReasonLength} to {DentistryDbContext.MaxReasonLength} characters."] });
        }

        var voidEntry = new OdontogramEntry
        {
            Id = Guid.NewGuid(),
            TenantId = scope.TenantId,
            UnitId = scope.UnitId,
            PatientId = patientId,
            Tooth = original.Tooth,
            Faces = original.Faces,
            Kind = original.Kind,
            Code = original.Code,
            Status = original.Status,
            ProcedureId = original.ProcedureId,
            PlanItemId = original.PlanItemId,
            EvolutionId = original.EvolutionId,
            AuthorId = scope.UserId,
            RecordedAt = Truncate(clock.GetUtcNow()),
            VoidsEntryId = original.Id,
            VoidReason = reason,
        };
        db.OdontogramEntries.Add(voidEntry);
        if (original.PlanItemId is { } planItemId
            && await db.TreatmentPlanItems.FirstOrDefaultAsync(item => item.Id == planItemId && item.DoneEntryId == original.Id, cancellationToken) is { } doneItem)
        {
            // Voiding the completion puts the item back to pending, in the same transaction.
            doneItem.Status = PlanItemStatuses.Pending;
            doneItem.DoneEntryId = null;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: "The entry is already voided.", extensions: new Dictionary<string, object?> { ["code"] = "entry-already-voided" });
        }

        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, Resource, "write"), cancellationToken);
        var names = await members.FindNamesAsync(scope.TenantId, [scope.UserId], cancellationToken);
        return Results.Created($"/api/dentistry/patients/{patientId}/odontogram/teeth/{voidEntry.Tooth}/history", ToResponse(voidEntry, names, voided: false));
    }

    /// <summary>A date alone means the end of that day (UTC); a timestamp is taken as is; null means now.</summary>
    private static DateTimeOffset? ParseMoment(string? at, TimeProvider clock)
    {
        if (string.IsNullOrWhiteSpace(at))
        {
            return Truncate(clock.GetUtcNow());
        }

        if (DateOnly.TryParseExact(at, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            return new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).AddTicks(-10);
        }

        return DateTimeOffset.TryParse(at, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var moment)
            ? Truncate(moment)
            : null;
    }

    /// <summary>Postgres keeps microseconds: stamping at that precision keeps the value read back equal to the value sent.</summary>
    private static DateTimeOffset Truncate(DateTimeOffset value) => new(value.UtcTicks - (value.UtcTicks % 10), TimeSpan.Zero);

    private static EntryResponse ToResponse(OdontogramEntry e, IReadOnlyDictionary<Guid, string> names, bool voided) =>
        new(
            e.Id,
            e.Tooth,
            e.Faces,
            e.Kind,
            e.Code,
            e.Status,
            e.ProcedureId,
            e.PlanItemId,
            e.EvolutionId,
            e.AuthorId,
            names.GetValueOrDefault(e.AuthorId, UnknownAuthor),
            e.RecordedAt,
            e.VoidsEntryId,
            e.VoidReason,
            voided);
}
