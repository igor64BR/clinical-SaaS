using System.Text.Json;
using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.MedicalRecords.Contracts;
using Clinical.MedicalRecords.Persistence;
using Clinical.Scheduling.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinical.MedicalRecords;

public static class MedicalRecordEndpoints
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 50;
    private const string UnknownAuthor = "Unknown author";

    public static IEndpointRouteBuilder MapMedicalRecordEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/medical-records")
            .WithTags("MedicalRecords")
            .WithMetadata(new ClinicalResourceMetadata(MedicalRecordAccess.RecordResource))
            .AddEndpointFilter<DeniedResponseAuditFilter>();

        group.MapGet("/templates/anamnesis", GetTemplateAsync)
            .RequirePermission(Permissions.MedicalRecordsRead)
            .Produces<AnamnesisTemplateResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{patientId:guid}", GetAsync)
            .RequirePermission(Permissions.MedicalRecordsRead)
            .Produces<MedicalRecordResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{patientId:guid}/anamnesis/versions", ListVersionsAsync)
            .RequirePermission(Permissions.MedicalRecordsRead)
            .Produces<IReadOnlyList<AnamnesisVersionResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{patientId:guid}/anamnesis", CreateAnamnesisAsync)
            .RequirePermission(Permissions.MedicalRecordsWrite)
            .RequireActiveProfessionalRegistry()
            .Produces<AnamnesisVersionResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{patientId:guid}/evolutions", ListEvolutionsAsync)
            .RequirePermission(Permissions.MedicalRecordsRead)
            .Produces<EvolutionPage>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{patientId:guid}/evolutions/{evolutionId:guid}", GetEvolutionAsync)
            .RequirePermission(Permissions.MedicalRecordsRead)
            .Produces<EvolutionResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{patientId:guid}/evolutions", CreateEvolutionAsync)
            .RequirePermission(Permissions.MedicalRecordsWrite)
            .RequireActiveProfessionalRegistry()
            .Produces<EvolutionResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{patientId:guid}/evolutions/{evolutionId:guid}/addenda", CreateAddendumAsync)
            .RequirePermission(Permissions.MedicalRecordsWrite)
            .RequireActiveProfessionalRegistry()
            .Produces<AddendumResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    private static async Task<IResult> GetTemplateAsync(
        ICurrentUser user,
        IEnumerable<IAnamnesisTemplate> templates,
        IClinicalAccessRecorder audit,
        CancellationToken cancellationToken)
    {
        // The form carries no patient data. Still audited: the route sits behind the clinical permission.
        if (user is not { TenantId: { } tenantId } || templates.FirstOrDefault() is not { } template)
        {
            return Results.NotFound();
        }

        await audit.RecordAsync(new ClinicalAccessEntry(tenantId, user.UserId, user.UnitId, null, "anamnesis-template", "read"), cancellationToken);
        return Results.Ok(new AnamnesisTemplateResponse(
            template.Specialty,
            template.Version,
            template.IsProvisional,
            [.. template.Fields.Select(field => new AnamnesisFieldResponse(field.Key, field.Type.ToString(), field.Required, field.IsAlert, field.Options ?? []))]));
    }

    private static async Task<IResult> GetAsync(
        Guid patientId,
        int? page,
        int? pageSize,
        MedicalRecordAccess access,
        MedicalRecordsDbContext db,
        IMembershipDirectory members,
        IEnumerable<IAnamnesisTemplate> templates,
        IClinicalAccessRecorder audit,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await access.AuthorizeAsync(patientId, MedicalRecordAccess.RecordResource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var pageNumber = Math.Max(page ?? 1, 1);
        var size = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
        var record = await db.MedicalRecords.AsNoTracking().FirstOrDefaultAsync(r => r.PatientId == patientId, cancellationToken);
        AnamnesisVersion? current = null;
        var evolutions = new List<Evolution>();
        var total = 0;
        if (record is not null)
        {
            current = await db.AnamnesisVersions.AsNoTracking().Where(v => v.MedicalRecordId == record.Id).OrderByDescending(v => v.Version).FirstOrDefaultAsync(cancellationToken);
            var query = db.Evolutions.AsNoTracking().Where(e => e.MedicalRecordId == record.Id);
            total = await query.CountAsync(cancellationToken);
            evolutions = await query.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id).Skip((pageNumber - 1) * size).Take(size).ToListAsync(cancellationToken);
        }

        var addenda = await AddendaOfAsync(db, evolutions.Select(e => e.Id).ToList(), cancellationToken);
        var names = await AuthorNamesAsync(members, scope.TenantId, evolutions, addenda, cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, MedicalRecordAccess.RecordResource, "read"), cancellationToken);

        var alerts = current is null
            ? []
            : AnamnesisEngine.Alerts(templates.FirstOrDefault(t => t.Specialty == current.TemplateSpecialty), ParseJson(current.Answers), current.AlertNote);
        return Results.Ok(new MedicalRecordResponse(
            record?.Id,
            patientId,
            scope.PatientName,
            alerts,
            current is null ? null : ToResponse(current),
            new EvolutionPage([.. evolutions.Select(e => ToResponse(e, addenda, names))], pageNumber, size, total)));
    }

    private static async Task<IResult> ListEvolutionsAsync(
        Guid patientId,
        int? page,
        int? pageSize,
        MedicalRecordAccess access,
        MedicalRecordsDbContext db,
        IMembershipDirectory members,
        IClinicalAccessRecorder audit,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await access.AuthorizeAsync(patientId, MedicalRecordAccess.RecordResource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var pageNumber = Math.Max(page ?? 1, 1);
        var size = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
        var query = db.Evolutions.AsNoTracking().Where(e => db.MedicalRecords.Any(r => r.Id == e.MedicalRecordId && r.PatientId == patientId));
        var total = await query.CountAsync(cancellationToken);
        var evolutions = await query.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id).Skip((pageNumber - 1) * size).Take(size).ToListAsync(cancellationToken);
        var addenda = await AddendaOfAsync(db, evolutions.Select(e => e.Id).ToList(), cancellationToken);
        var names = await AuthorNamesAsync(members, scope.TenantId, evolutions, addenda, cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, "evolution", "read"), cancellationToken);
        return Results.Ok(new EvolutionPage([.. evolutions.Select(e => ToResponse(e, addenda, names))], pageNumber, size, total));
    }

    private static async Task<IResult> GetEvolutionAsync(
        Guid patientId,
        Guid evolutionId,
        MedicalRecordAccess access,
        MedicalRecordsDbContext db,
        IMembershipDirectory members,
        IClinicalAccessRecorder audit,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await access.AuthorizeAsync(patientId, MedicalRecordAccess.RecordResource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var evolution = await db.Evolutions.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == evolutionId && db.MedicalRecords.Any(r => r.Id == e.MedicalRecordId && r.PatientId == patientId), cancellationToken);
        if (evolution is null)
        {
            return Results.NotFound();
        }

        var addenda = await AddendaOfAsync(db, [evolution.Id], cancellationToken);
        var names = await AuthorNamesAsync(members, scope.TenantId, [evolution], addenda, cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, "evolution", "read"), cancellationToken);
        return Results.Ok(ToResponse(evolution, addenda, names));
    }

    private static async Task<IResult> ListVersionsAsync(
        Guid patientId,
        MedicalRecordAccess access,
        MedicalRecordsDbContext db,
        IClinicalAccessRecorder audit,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await access.AuthorizeAsync(patientId, MedicalRecordAccess.RecordResource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var versions = await db.AnamnesisVersions.AsNoTracking()
            .Where(v => db.MedicalRecords.Any(r => r.Id == v.MedicalRecordId && r.PatientId == patientId))
            .OrderByDescending(v => v.Version)
            .ToListAsync(cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, "anamnesis", "read"), cancellationToken);
        return Results.Ok(versions.Select(ToResponse).ToList());
    }

    private static async Task<IResult> CreateAnamnesisAsync(
        Guid patientId,
        AnamnesisRequest request,
        MedicalRecordAccess access,
        MedicalRecordsDbContext db,
        IEnumerable<IAnamnesisTemplate> templates,
        IClinicalAccessRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await access.AuthorizeAsync(patientId, MedicalRecordAccess.RecordResource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        if (templates.FirstOrDefault() is not { } template)
        {
            return Results.NotFound();
        }

        var errors = AnamnesisEngine.Validate(template, request.Answers);
        if (request.AlertNote is { Length: > AnamnesisEngine.MaxAlertNoteLength })
        {
            errors["alertNote"] = [$"At most {AnamnesisEngine.MaxAlertNoteLength} characters."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var record = await GetOrCreateRecordAsync(db, scope, patientId, clock, cancellationToken);
        var latest = await db.AnamnesisVersions.Where(v => v.MedicalRecordId == record.Id).MaxAsync(v => (int?)v.Version, cancellationToken) ?? 0;
        var version = new AnamnesisVersion
        {
            Id = Guid.NewGuid(),
            TenantId = scope.TenantId,
            MedicalRecordId = record.Id,
            Version = latest + 1,
            TemplateSpecialty = template.Specialty,
            TemplateVersion = template.Version,
            Answers = request.Answers.GetRawText(),
            AlertNote = string.IsNullOrWhiteSpace(request.AlertNote) ? null : request.AlertNote.Trim(),
            AuthorUserId = scope.UserId,
            UnitId = scope.UnitId,
            CreatedAt = clock.GetUtcNow(),
        };
        db.AnamnesisVersions.Add(version);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: "Another version was saved at the same time.", extensions: new Dictionary<string, object?> { ["code"] = "anamnesis-version-conflict" });
        }

        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, "anamnesis", "create"), cancellationToken);
        return Results.Created($"/api/medical-records/{patientId}/anamnesis/versions", ToResponse(version));
    }

    private static async Task<IResult> CreateEvolutionAsync(
        Guid patientId,
        EvolutionRequest request,
        MedicalRecordAccess access,
        MedicalRecordsDbContext db,
        IEnumerable<IEvolutionExtension> extensions,
        IAppointmentDirectory appointments,
        IMembershipDirectory members,
        IClinicalAccessRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await access.AuthorizeAsync(patientId, MedicalRecordAccess.RecordResource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var errors = new Dictionary<string, string[]>();
        var text = request.Text?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > MedicalRecordsDbContext.MaxTextLength)
        {
            errors["text"] = [$"Text is required, up to {MedicalRecordsDbContext.MaxTextLength} characters."];
        }

        string? payload = null;
        if (request.SpecialtyPayload is { ValueKind: not (JsonValueKind.Undefined or JsonValueKind.Null) } specialty)
        {
            if (extensions.FirstOrDefault() is not { } extension)
            {
                errors["specialtyPayload"] = ["No specialty accepts a payload."];
            }
            else
            {
                foreach (var (field, messages) in extension.Validate(specialty))
                {
                    errors[$"specialtyPayload.{field}"] = messages;
                }
            }

            payload = specialty.GetRawText();
        }

        if (request.AppointmentId is { } appointmentId
            && !await appointments.IsLiveAppointmentOfPatientAsync(scope.TenantId, appointmentId, patientId, scope.UnitId, cancellationToken))
        {
            errors["appointmentId"] = ["Not a live appointment of this patient in the active unit."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var record = await GetOrCreateRecordAsync(db, scope, patientId, clock, cancellationToken);
        var evolution = new Evolution
        {
            Id = Guid.NewGuid(),
            TenantId = scope.TenantId,
            MedicalRecordId = record.Id,
            Text = text!,
            AppointmentId = request.AppointmentId,
            SpecialtyPayload = payload,
            AuthorUserId = scope.UserId,
            UnitId = scope.UnitId,
            CreatedAt = clock.GetUtcNow(),
        };
        db.Evolutions.Add(evolution);
        await db.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, "evolution", "create"), cancellationToken);
        var names = await AuthorNamesAsync(members, scope.TenantId, [evolution], [], cancellationToken);
        return Results.Created($"/api/medical-records/{patientId}/evolutions/{evolution.Id}", ToResponse(evolution, [], names));
    }

    private static async Task<IResult> CreateAddendumAsync(
        Guid patientId,
        Guid evolutionId,
        AddendumRequest request,
        MedicalRecordAccess access,
        MedicalRecordsDbContext db,
        IMembershipDirectory members,
        IClinicalAccessRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var (scope, failure) = await access.AuthorizeAsync(patientId, MedicalRecordAccess.RecordResource, cancellationToken);
        if (scope is null)
        {
            return failure!;
        }

        var evolution = await db.Evolutions.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == evolutionId && db.MedicalRecords.Any(r => r.Id == e.MedicalRecordId && r.PatientId == patientId), cancellationToken);
        if (evolution is null)
        {
            return Results.NotFound();
        }

        if (evolution.AuthorUserId != scope.UserId)
        {
            await access.DenyAsync(patientId, "addendum", cancellationToken);
            return MedicalRecordAccess.Forbidden();
        }

        var errors = new Dictionary<string, string[]>();
        var reason = request.Reason?.Trim();
        var text = request.Text?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > MedicalRecordsDbContext.MaxReasonLength)
        {
            errors["reason"] = [$"Reason is required, up to {MedicalRecordsDbContext.MaxReasonLength} characters."];
        }

        if (string.IsNullOrEmpty(text) || text.Length > MedicalRecordsDbContext.MaxTextLength)
        {
            errors["text"] = [$"Text is required, up to {MedicalRecordsDbContext.MaxTextLength} characters."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var addendum = new Addendum
        {
            Id = Guid.NewGuid(),
            TenantId = scope.TenantId,
            EvolutionId = evolutionId,
            Reason = reason!,
            Text = text!,
            AuthorUserId = scope.UserId,
            UnitId = scope.UnitId,
            CreatedAt = clock.GetUtcNow(),
        };
        db.Addenda.Add(addendum);
        await db.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync(new ClinicalAccessEntry(scope.TenantId, scope.UserId, scope.UnitId, patientId, "addendum", "create"), cancellationToken);
        var names = await AuthorNamesAsync(members, scope.TenantId, [], new Dictionary<Guid, List<Addendum>> { [evolutionId] = [addendum] }, cancellationToken);
        return Results.Created($"/api/medical-records/{patientId}/evolutions/{evolutionId}", ToResponse(addendum, names));
    }

    private static async Task<MedicalRecord> GetOrCreateRecordAsync(
        MedicalRecordsDbContext db,
        ClinicalScope scope,
        Guid patientId,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (await db.MedicalRecords.FirstOrDefaultAsync(r => r.PatientId == patientId, cancellationToken) is { } existing)
        {
            return existing;
        }

        var record = new MedicalRecord
        {
            Id = Guid.NewGuid(),
            TenantId = scope.TenantId,
            PatientId = patientId,
            UnitId = scope.UnitId,
            CreatedBy = scope.UserId,
            CreatedAt = clock.GetUtcNow(),
        };
        db.MedicalRecords.Add(record);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return record;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Lost the race with another first write: use the record that won.
            db.Entry(record).State = EntityState.Detached;
            return await db.MedicalRecords.FirstAsync(r => r.PatientId == patientId, cancellationToken);
        }
    }

    private static async Task<Dictionary<Guid, List<Addendum>>> AddendaOfAsync(MedicalRecordsDbContext db, List<Guid> evolutionIds, CancellationToken cancellationToken)
    {
        if (evolutionIds.Count == 0)
        {
            return [];
        }

        var rows = await db.Addenda.AsNoTracking().Where(a => evolutionIds.Contains(a.EvolutionId)).OrderBy(a => a.CreatedAt).ThenBy(a => a.Id).ToListAsync(cancellationToken);
        return rows.GroupBy(a => a.EvolutionId).ToDictionary(g => g.Key, g => g.ToList());
    }

    private static JsonElement ParseJson(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static AnamnesisVersionResponse ToResponse(AnamnesisVersion v) =>
        new(v.Id, v.Version, v.TemplateSpecialty, v.TemplateVersion, ParseJson(v.Answers), v.AlertNote, v.AuthorUserId, v.UnitId, v.CreatedAt);

    /// <summary>One query for every author of the evolutions and their addenda (no N+1).</summary>
    private static async Task<IReadOnlyDictionary<Guid, string>> AuthorNamesAsync(
        IMembershipDirectory members,
        Guid tenantId,
        IEnumerable<Evolution> evolutions,
        Dictionary<Guid, List<Addendum>> addenda,
        CancellationToken cancellationToken)
    {
        var ids = evolutions.Select(e => e.AuthorUserId).Concat(addenda.Values.SelectMany(list => list.Select(a => a.AuthorUserId))).Distinct().ToList();
        return await members.FindNamesAsync(tenantId, ids, cancellationToken);
    }

    private static string NameOf(IReadOnlyDictionary<Guid, string> names, Guid userId) => names.GetValueOrDefault(userId, UnknownAuthor);

    private static AddendumResponse ToResponse(Addendum a, IReadOnlyDictionary<Guid, string> names) =>
        new(a.Id, a.Reason, a.Text, a.AuthorUserId, NameOf(names, a.AuthorUserId), a.UnitId, a.CreatedAt);

    private static EvolutionResponse ToResponse(Evolution e, Dictionary<Guid, List<Addendum>> addenda, IReadOnlyDictionary<Guid, string> names) =>
        new(
            e.Id,
            e.Text,
            e.AppointmentId,
            e.SpecialtyPayload is null ? null : ParseJson(e.SpecialtyPayload),
            e.AuthorUserId,
            NameOf(names, e.AuthorUserId),
            e.UnitId,
            e.CreatedAt,
            addenda.TryGetValue(e.Id, out var list) ? [.. list.Select(a => ToResponse(a, names))] : []);
}
