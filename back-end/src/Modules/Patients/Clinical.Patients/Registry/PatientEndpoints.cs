using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Patients.Persistence;
using Clinical.Patients.Security;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinical.Patients.Registry;

public static class PatientEndpoints
{
    public const int PageSize = 20;
    public const int MaxPageSize = 50;
    private const int MaxSearchTokens = 5;

    public static IEndpointRouteBuilder MapPatientEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/patients").WithTags("Patients");

        group.MapGet("/", SearchAsync)
            .RequirePermission(Permissions.PatientsRead)
            .Produces<PatientPage>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id:guid}", GetAsync)
            .RequirePermission(Permissions.PatientsRead)
            .Produces<PatientResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .RequirePermission(Permissions.PatientsWrite)
            .Produces<PatientResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", UpdateAsync)
            .RequirePermission(Permissions.PatientsWrite)
            .Produces<PatientResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id:guid}/document", ChangeDocumentAsync)
            .RequirePermission(Permissions.PatientsChangeDocument)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/guardians", AddGuardianAsync)
            .RequirePermission(Permissions.PatientsWrite)
            .Produces<GuardianshipResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:guid}/guardians/{guardianId:guid}", RemoveGuardianAsync)
            .RequirePermission(Permissions.PatientsWrite)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/guardians/{guardianId:guid}/verify", VerifyGuardianAsync)
            .RequirePermission(Permissions.PatientsChangeDocument)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    private static async Task<IResult> SearchAsync(
        string? q,
        string? cursor,
        int? pageSize,
        PatientsDbContext db,
        IFieldProtector protector,
        ITenantContext tenant,
        CancellationToken cancellationToken)
    {
        var size = pageSize ?? PageSize;
        if (size is < 1 or > MaxPageSize)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["pageSize"] = [$"Page size must be between 1 and {MaxPageSize}."] });
        }

        var recent = string.IsNullOrWhiteSpace(q);
        PatientCursor? after = null;
        if (cursor is not null && !PatientCursor.TryDecode(cursor, recent ? PatientCursor.RecentMode : PatientCursor.SearchMode, out after))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["cursor"] = ["Invalid cursor."] });
        }

        var query = db.Patients.AsNoTracking();
        if (recent)
        {
            if (after is not null)
            {
                var at = after.ActivityAt;
                var id = after.Id;
                query = query.Where(p => p.ActivityAt < at || (p.ActivityAt == at && p.Id.CompareTo(id) < 0));
            }

            var rows = await query
                .OrderByDescending(p => p.ActivityAt)
                .ThenByDescending(p => p.Id)
                .Take(size + 1)
                .Select(p => new { Summary = new PatientSummary(p.Id, p.FullName, p.SocialName, p.BirthDate), p.ActivityAt })
                .ToListAsync(cancellationToken);
            return Results.Ok(ToPage(rows, size, r => r.Summary, r => PatientCursor.Recent(r.ActivityAt, r.Summary.Id)));
        }

        query = Filter(query, q!, protector, tenant.TenantId!.Value);
        if (after is not null)
        {
            var key = after.Key;
            var id = after.Id;
            query = query.Where(p => p.SearchName.CompareTo(key) > 0 || (p.SearchName == key && p.Id.CompareTo(id) > 0));
        }

        var found = await query
            .OrderBy(p => p.SearchName)
            .ThenBy(p => p.Id)
            .Take(size + 1)
            .Select(p => new { Summary = new PatientSummary(p.Id, p.FullName, p.SocialName, p.BirthDate), p.SearchName })
            .ToListAsync(cancellationToken);
        return Results.Ok(ToPage(found, size, r => r.Summary, r => PatientCursor.Search(r.SearchName, r.Summary.Id)));
    }

    private static PatientPage ToPage<T>(List<T> rows, int size, Func<T, PatientSummary> summary, Func<T, PatientCursor> cursorOf)
    {
        var hasMore = rows.Count > size;
        var items = rows.Take(size).ToList();
        return new PatientPage(items.Select(summary).ToList(), hasMore ? cursorOf(items[^1]).Encode() : null);
    }

    private static IQueryable<Patient> Filter(IQueryable<Patient> query, string q, IFieldProtector protector, Guid tenantId)
    {
        var cpf = PatientIdentifiers.NormalizeCpf(q);
        var mobile = PatientIdentifiers.NormalizeMobile(q);
        if (cpf is not null || mobile is not null)
        {
            var cpfIndex = cpf is null ? null : protector.BlindIndex(tenantId, "cpf", cpf);
            var mobileIndex = mobile is null ? null : protector.BlindIndex(tenantId, "mobile", mobile);
            return query.Where(p => (cpfIndex != null && p.CpfIndex == cpfIndex) || (mobileIndex != null && p.MobileIndex == mobileIndex));
        }

        foreach (var token in PatientIdentifiers.NormalizeName(q).Split(' ').Take(MaxSearchTokens))
        {
            var pattern = $"%{EscapeLike(token)}%";
            query = query.Where(p => EF.Functions.ILike(p.SearchName, pattern, "\\"));
        }

        return query;
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        PatientsDbContext db,
        IFieldProtector protector,
        ClinicCalendar calendar,
        CancellationToken cancellationToken)
    {
        var patient = await db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return patient is null
            ? Results.NotFound()
            : Results.Ok(await ToResponseAsync(db, protector, calendar, patient, cancellationToken));
    }

    private static async Task<IResult> CreateAsync(
        PatientRequest request,
        PatientsDbContext db,
        IFieldProtector protector,
        ClinicCalendar calendar,
        ICurrentUser user,
        ITenantContext tenant,
        IPatientChangeRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var today = await calendar.TodayAsync(cancellationToken);
        var errors = PatientRequestValidator.Validate(request, today);
        var isMinor = request.BirthDate is { } birth && PatientRequestValidator.IsMinor(birth, today);
        if (isMinor && request.GuardianPatientId is null)
        {
            errors["guardianPatientId"] = ["A guardian is required for patients under 18."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        Patient? guardian = null;
        if (request.GuardianPatientId is { } guardianId)
        {
            guardian = await db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == guardianId, cancellationToken);
            if (guardian is null)
            {
                return Results.NotFound();
            }

            if (PatientRequestValidator.IsMinor(guardian.BirthDate, today))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["guardianPatientId"] = ["The guardian must be an adult."] });
            }
        }

        var tenantId = tenant.TenantId!.Value;
        var now = clock.GetUtcNow();
        var cpf = PatientIdentifiers.NormalizeCpf(request.Cpf)!;
        var mobile = PatientIdentifiers.NormalizeMobile(request.Mobile)!;
        var cpfIndex = protector.BlindIndex(tenantId, "cpf", cpf);
        if (await db.Patients.AnyAsync(p => p.CpfIndex == cpfIndex, cancellationToken))
        {
            return CpfConflict();
        }

        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FullName = request.FullName!.Trim(),
            SocialName = PatientMapper.Clean(request.SocialName),
            CpfCipher = protector.Protect(tenantId, cpf),
            CpfIndex = cpfIndex,
            BirthDate = request.BirthDate!.Value,
            Email = PatientMapper.Clean(request.Email),
            MobileCipher = protector.Protect(tenantId, mobile),
            MobileIndex = protector.BlindIndex(tenantId, "mobile", mobile),
            OriginUnitId = user.UnitId!.Value,
            CreatedAt = now,
            CreatedBy = user.UserId!.Value,
        };
        patient.SearchName = PatientMapper.SearchNameOf(patient.FullName, patient.SocialName);
        PatientMapper.ApplyAddress(patient, request.Address);
        db.Patients.Add(patient);
        if (guardian is not null)
        {
            db.Guardianships.Add(NewLink(patient.Id, guardian.Id, tenantId, now));
        }

        if (await TrySaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        await RecordAsync(audit, user, tenantId, patient.Id, "created", ["full_name", "cpf", "birth_date", "mobile"], cancellationToken);
        var response = await ToResponseAsync(db, protector, calendar, patient, cancellationToken);
        return Results.Created($"/api/patients/{patient.Id}", response);
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        PatientUpdateRequest request,
        PatientsDbContext db,
        IFieldProtector protector,
        ClinicCalendar calendar,
        ICurrentUser user,
        IPatientChangeRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var patient = await db.Patients.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (patient is null)
        {
            return Results.NotFound();
        }

        if (patient.AnonymizedAt is not null)
        {
            return Results.Problem(title: "The patient was anonymized.", statusCode: StatusCodes.Status409Conflict);
        }

        var today = await calendar.TodayAsync(cancellationToken);
        var errors = PatientRequestValidator.Validate(request, today);
        if (errors.Count == 0
            && PatientRequestValidator.IsMinor(request.BirthDate!.Value, today)
            && !await db.Guardianships.AnyAsync(link => link.PatientId == id, cancellationToken))
        {
            errors["birthDate"] = ["A patient under 18 needs a guardian. Link one first."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var newEmail = PatientMapper.Clean(request.Email);
        if (!string.Equals(patient.Email, newEmail, StringComparison.OrdinalIgnoreCase)
            && (patient.UserId is not null || await db.AccountLinks.AnyAsync(link => link.PatientId == id, cancellationToken)))
        {
            return Results.Problem(title: "The patient record is linked to an account. Unlink it before changing the e-mail.", statusCode: StatusCodes.Status409Conflict);
        }

        var changed = new List<string>();
        var mobile = PatientIdentifiers.NormalizeMobile(request.Mobile)!;
        var before = (patient.FullName, patient.SocialName, patient.BirthDate, patient.Email, Address: PatientMapper.AddressOf(patient));
        var currentMobile = protector.Unprotect(patient.TenantId, patient.MobileCipher);

        patient.FullName = request.FullName!.Trim();
        patient.SocialName = PatientMapper.Clean(request.SocialName);
        patient.BirthDate = request.BirthDate!.Value;
        patient.Email = PatientMapper.Clean(request.Email);
        PatientMapper.ApplyAddress(patient, request.Address);
        patient.SearchName = PatientMapper.SearchNameOf(patient.FullName, patient.SocialName);
        if (currentMobile != mobile)
        {
            patient.MobileCipher = protector.Protect(patient.TenantId, mobile);
            patient.MobileIndex = protector.BlindIndex(patient.TenantId, "mobile", mobile);
            changed.Add("mobile");
        }

        AddIfChanged(changed, "full_name", before.FullName != patient.FullName);
        AddIfChanged(changed, "social_name", before.SocialName != patient.SocialName);
        AddIfChanged(changed, "birth_date", before.BirthDate != patient.BirthDate);
        AddIfChanged(changed, "email", before.Email != patient.Email);
        AddIfChanged(changed, "address", before.Address != PatientMapper.AddressOf(patient));

        if (changed.Count > 0)
        {
            patient.UpdatedAt = clock.GetUtcNow();
            patient.UpdatedBy = user.UserId;
            await db.SaveChangesAsync(cancellationToken);
            await RecordAsync(audit, user, patient.TenantId, patient.Id, "updated", changed, cancellationToken);
        }

        return Results.Ok(await ToResponseAsync(db, protector, calendar, patient, cancellationToken));
    }

    private static async Task<IResult> ChangeDocumentAsync(
        Guid id,
        DocumentChangeRequest request,
        PatientsDbContext db,
        IFieldProtector protector,
        ICurrentUser user,
        IPatientChangeRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var patient = await db.Patients.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (patient is null)
        {
            return Results.NotFound();
        }

        if (patient.AnonymizedAt is not null)
        {
            return Results.Problem(title: "The patient was anonymized.", statusCode: StatusCodes.Status409Conflict);
        }

        if (PatientRequestValidator.ValidateDocument(request) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var cpf = PatientIdentifiers.NormalizeCpf(request.Cpf)!;
        var cpfIndex = protector.BlindIndex(patient.TenantId, "cpf", cpf);
        if (cpfIndex.AsSpan().SequenceEqual(patient.CpfIndex))
        {
            return Results.NoContent();
        }

        if (await db.Patients.AnyAsync(p => p.CpfIndex == cpfIndex, cancellationToken))
        {
            return CpfConflict();
        }

        patient.CpfCipher = protector.Protect(patient.TenantId, cpf);
        patient.CpfIndex = cpfIndex;
        patient.UpdatedAt = clock.GetUtcNow();
        patient.UpdatedBy = user.UserId;
        if (await TrySaveAsync(db, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        await RecordAsync(audit, user, patient.TenantId, patient.Id, "document_changed", ["cpf"], cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> AddGuardianAsync(
        Guid id,
        GuardianRequest request,
        PatientsDbContext db,
        ClinicCalendar calendar,
        ICurrentUser user,
        IPatientChangeRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var patient = await db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (patient is null)
        {
            return Results.NotFound();
        }

        if (request.GuardianPatientId is not { } guardianId)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["guardianPatientId"] = ["Guardian is required."] });
        }

        var guardian = await db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == guardianId, cancellationToken);
        if (guardian is null)
        {
            return Results.NotFound();
        }

        var today = await calendar.TodayAsync(cancellationToken);
        if (guardianId == id || PatientRequestValidator.IsMinor(guardian.BirthDate, today))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["guardianPatientId"] = ["The guardian must be another adult patient."] });
        }

        if (await db.Guardianships.AnyAsync(link => link.PatientId == id && link.GuardianPatientId == guardianId, cancellationToken))
        {
            return Results.Problem(title: "Guardian already linked.", statusCode: StatusCodes.Status409Conflict);
        }

        var link = NewLink(id, guardianId, patient.TenantId, clock.GetUtcNow());
        db.Guardianships.Add(link);
        await db.SaveChangesAsync(cancellationToken);
        await db.Patients.Where(p => p.Id == id && p.NeedsGuardian).ExecuteUpdateAsync(set => set.SetProperty(p => p.NeedsGuardian, false), cancellationToken);
        await RecordAsync(audit, user, patient.TenantId, id, "guardian_added", [], cancellationToken);
        var body = new GuardianshipResponse(guardianId, guardian.FullName, link.Status, null);
        return Results.Created($"/api/patients/{id}/guardians/{guardianId}", body);
    }

    private static async Task<IResult> RemoveGuardianAsync(
        Guid id,
        Guid guardianId,
        PatientsDbContext db,
        ClinicCalendar calendar,
        ICurrentUser user,
        IPatientChangeRecorder audit,
        CancellationToken cancellationToken)
    {
        var patient = await db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        var link = patient is null
            ? null
            : await db.Guardianships.FirstOrDefaultAsync(l => l.PatientId == id && l.GuardianPatientId == guardianId, cancellationToken);
        if (patient is null || link is null)
        {
            return Results.NotFound();
        }

        var today = await calendar.TodayAsync(cancellationToken);
        if (PatientRequestValidator.IsMinor(patient.BirthDate, today) && await db.Guardianships.CountAsync(l => l.PatientId == id, cancellationToken) == 1)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["guardianPatientId"] = ["A patient under 18 must keep at least one guardian."] });
        }

        db.Guardianships.Remove(link);
        await db.SaveChangesAsync(cancellationToken);
        await RecordAsync(audit, user, patient.TenantId, id, "guardian_removed", [], cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> VerifyGuardianAsync(
        Guid id,
        Guid guardianId,
        PatientsDbContext db,
        ICurrentUser user,
        IPatientChangeRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var link = await db.Guardianships.FirstOrDefaultAsync(l => l.PatientId == id && l.GuardianPatientId == guardianId, cancellationToken);
        if (link is null)
        {
            return Results.NotFound();
        }

        if (link.Status != Guardianship.Verified)
        {
            link.Status = Guardianship.Verified;
            link.VerifiedBy = user.UserId;
            link.VerifiedAt = clock.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
            await RecordAsync(audit, user, link.TenantId, id, "guardian_verified", [], cancellationToken);
        }

        return Results.NoContent();
    }

    private static Guardianship NewLink(Guid patientId, Guid guardianId, Guid tenantId, DateTimeOffset now) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PatientId = patientId,
            GuardianPatientId = guardianId,
            Status = Guardianship.PendingDocument,
            CreatedAt = now,
        };

    private static async Task<PatientResponse> ToResponseAsync(
        PatientsDbContext db,
        IFieldProtector protector,
        ClinicCalendar calendar,
        Patient patient,
        CancellationToken cancellationToken)
    {
        var links = await db.Guardianships.AsNoTracking()
            .Where(l => l.PatientId == patient.Id)
            .OrderBy(l => l.CreatedAt)
            .ThenBy(l => l.Id)
            .ToListAsync(cancellationToken);
        var guardianIds = links.Select(l => l.GuardianPatientId).ToList();
        var names = await db.Patients.AsNoTracking()
            .Where(p => guardianIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.FullName, cancellationToken);
        var guardians = links
            .Select(l => new GuardianshipResponse(l.GuardianPatientId, names.GetValueOrDefault(l.GuardianPatientId, string.Empty), l.Status, l.VerifiedAt))
            .ToList();
        return PatientMapper.ToResponse(patient, protector, await calendar.TodayAsync(cancellationToken), guardians);
    }

    /// <summary>Saves; a unique violation on the CPF index (concurrent registration) becomes the same 409 as the pre-check.</summary>
    private static async Task<IResult?> TrySaveAsync(PatientsDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return CpfConflict();
        }
    }

    private static IResult CpfConflict() =>
        Results.Problem(title: "A patient with this CPF is already registered.", statusCode: StatusCodes.Status409Conflict);

    private static Task RecordAsync(
        IPatientChangeRecorder audit,
        ICurrentUser user,
        Guid tenantId,
        Guid patientId,
        string action,
        IReadOnlyCollection<string> fields,
        CancellationToken cancellationToken) =>
        audit.RecordAsync(new PatientChangeEntry(tenantId, user.UserId, user.UnitId, patientId, action, fields), cancellationToken);

    private static void AddIfChanged(List<string> fields, string name, bool changed)
    {
        if (changed)
        {
            fields.Add(name);
        }
    }

    private static string EscapeLike(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
