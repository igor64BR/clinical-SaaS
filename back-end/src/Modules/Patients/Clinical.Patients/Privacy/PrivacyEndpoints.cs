using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Organizations.Contracts;
using Clinical.Patients.Persistence;
using Clinical.Patients.Registry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Clinical.Patients.Privacy;

/// <summary>Rights of the data subject (LGPD art. 18): consent, requests, export, erasure and the access log.</summary>
public static class PrivacyEndpoints
{
    public const string AccessLogViewed = "access_log_viewed";

    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 50;
    private const int MaxPage = 10_000;
    private const int MaxResponseLength = 2000;

    public static IEndpointRouteBuilder MapPrivacyEndpoints(this IEndpointRouteBuilder routes)
    {
        var me = routes.MapGroup("/api/me/privacy").WithTags("Privacy");

        me.MapGet("/", StatusAsync).RequirePermission(Permissions.PrivacySelf)
            .Produces<PrivacyStatusResponse>().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
        me.MapGet("/consents", ListConsentsAsync).RequirePermission(Permissions.PrivacySelf)
            .Produces<IReadOnlyList<ConsentResponse>>().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
        me.MapPost("/consents", AcceptConsentAsync).RequirePermission(Permissions.PrivacySelf)
            .Produces<ConsentResponse>().Produces<ConsentResponse>(StatusCodes.Status201Created).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
        me.MapGet("/requests", ListOwnRequestsAsync).RequirePermission(Permissions.PrivacySelf)
            .Produces<IReadOnlyList<PrivacyRequestResponse>>().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
        me.MapPost("/requests", OpenOwnRequestAsync).RequirePermission(Permissions.PrivacySelf)
            .Produces<PrivacyRequestResponse>(StatusCodes.Status201Created).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        me.MapGet("/exports/{id:guid}", DownloadExportAsync).RequirePermission(Permissions.PrivacySelf)
            .Produces(StatusCodes.Status200OK, contentType: "application/json", additionalContentTypes: "application/pdf").ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status410Gone);
        me.MapGet("/access-log", AccessLogAsync).RequirePermission(Permissions.PrivacySelf)
            .Produces<AccessLogPage>().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        routes.MapPost("/api/patients/{id:guid}/account-link", LinkAccountAsync).WithTags("Privacy")
            .RequirePermission(Permissions.PrivacyRequestsManage)
            .Produces<AccountLinkResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        routes.MapPost("/api/patients/{id:guid}/privacy-requests", OpenAtDeskAsync).WithTags("Privacy")
            .RequirePermission(Permissions.PrivacyRequestsManage)
            .Produces<PrivacyRequestResponse>(StatusCodes.Status201Created).ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        var staff = routes.MapGroup("/api/privacy-requests").WithTags("Privacy");
        staff.MapGet("/", ListRequestsAsync).RequirePermission(Permissions.PrivacyRequestsManage)
            .Produces<PrivacyRequestPage>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);
        staff.MapPost("/{id:guid}/resolve", ResolveAsync).RequirePermission(Permissions.PrivacyRequestsManage)
            .Produces<PrivacyRequestResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        staff.MapPost("/{id:guid}/reject", RejectAsync).RequirePermission(Permissions.PrivacyRequestsManage)
            .Produces<PrivacyRequestResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        return routes;
    }

    // ---- data subject -------------------------------------------------------------------------------------------

    private static async Task<IResult> StatusAsync(Guid? patientId, SubjectResolver resolver, PatientsDbContext db, IOptions<PrivacyOptions> options, CancellationToken cancellationToken)
    {
        var (subject, failure) = await resolver.ResolveAsync(patientId, cancellationToken);
        if (failure is not null)
        {
            return failure;
        }

        var ownId = subject!.Own.Id;
        var wardIds = await db.Guardianships.AsNoTracking()
            .Where(link => link.GuardianPatientId == ownId && link.Status == Guardianship.Verified)
            .Select(link => link.PatientId)
            .ToListAsync(cancellationToken);
        var dependents = await db.Patients.AsNoTracking()
            .Where(patient => wardIds.Contains(patient.Id))
            .OrderBy(patient => patient.FullName).ThenBy(patient => patient.Id)
            .Select(patient => new DependentResponse(patient.Id, patient.FullName))
            .ToListAsync(cancellationToken);
        var versions = options.Value;
        return Results.Ok(new PrivacyStatusResponse(
            subject.Target.Id, subject.Target.FullName, await ConsentRequiredAsync(db, subject.Target.Id, versions, cancellationToken), versions.TermsVersion, versions.PolicyVersion, dependents));
    }

    private static async Task<bool> ConsentRequiredAsync(PatientsDbContext db, Guid patientId, PrivacyOptions versions, CancellationToken cancellationToken)
    {
        var accepted = await db.Consents.AsNoTracking()
            .Where(c => c.PatientId == patientId)
            .Select(c => new { c.Document, c.Version })
            .ToListAsync(cancellationToken);
        return !accepted.Contains(new { Document = Consent.Terms, Version = versions.TermsVersion })
            || !accepted.Contains(new { Document = Consent.PrivacyPolicy, Version = versions.PolicyVersion });
    }

    private static async Task<IResult> ListConsentsAsync(Guid? patientId, SubjectResolver resolver, PatientsDbContext db, CancellationToken cancellationToken)
    {
        var (subject, failure) = await resolver.ResolveAsync(patientId, cancellationToken);
        if (failure is not null)
        {
            return failure;
        }

        var targetId = subject!.Target.Id;
        var rows = await db.Consents.AsNoTracking().Where(c => c.PatientId == targetId).OrderByDescending(c => c.AcceptedAt).ThenByDescending(c => c.Id).ToListAsync(cancellationToken);
        return Results.Ok(rows.Select(ToResponse).ToList());
    }

    private static async Task<IResult> AcceptConsentAsync(
        Guid? patientId,
        ConsentRequest request,
        SubjectResolver resolver,
        PatientsDbContext db,
        IOptions<PrivacyOptions> options,
        ICurrentUser user,
        IPatientChangeRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var (subject, failure) = await resolver.ResolveAsync(patientId, cancellationToken);
        if (failure is not null)
        {
            return failure;
        }

        var versions = options.Value;
        var current = request.Document switch
        {
            Consent.Terms => versions.TermsVersion,
            Consent.PrivacyPolicy => versions.PolicyVersion,
            _ => null,
        };
        if (current is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["document"] = ["Document must be terms or privacy."] });
        }

        if (request.Version != current)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["version"] = ["Only the current version can be accepted."] });
        }

        var target = subject!.Target;
        var document = request.Document!;
        var existing = await db.Consents.AsNoTracking().FirstOrDefaultAsync(c => c.PatientId == target.Id && c.Document == document && c.Version == current, cancellationToken);
        if (existing is not null)
        {
            return Results.Ok(ToResponse(existing));
        }

        var consent = new Consent
        {
            Id = Guid.CreateVersion7(),
            TenantId = target.TenantId,
            PatientId = target.Id,
            Document = document,
            Version = current,
            Purpose = document == Consent.Terms ? "platform_use" : "health_data_processing",
            LegalBasis = document == Consent.Terms ? "contract_execution" : "consent",
            AcceptedAt = clock.GetUtcNow(),
            Channel = Consent.ChannelApp,
            RecordedBy = user.UserId!.Value,
        };
        db.Consents.Add(consent);
        await db.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync(new PatientChangeEntry(target.TenantId, user.UserId, user.UnitId, target.Id, "consent_accepted", [document]), cancellationToken);
        return Results.Created($"/api/me/privacy/consents/{consent.Id}", ToResponse(consent));
    }

    private static ConsentResponse ToResponse(Consent c) => new(c.Id, c.Document, c.Version, c.Purpose, c.LegalBasis, c.AcceptedAt, c.Channel);

    private static async Task<IResult> ListOwnRequestsAsync(Guid? patientId, SubjectResolver resolver, PatientsDbContext db, PrivacyRequestService requests, CancellationToken cancellationToken)
    {
        var (subject, failure) = await resolver.ResolveAsync(patientId, cancellationToken);
        if (failure is not null)
        {
            return failure;
        }

        var targetId = subject!.Target.Id;
        var rows = await db.DataSubjectRequests.AsNoTracking().Where(r => r.PatientId == targetId).OrderByDescending(r => r.OpenedAt).ThenByDescending(r => r.Id).ToListAsync(cancellationToken);
        return Results.Ok(await requests.ToResponsesAsync(rows, cancellationToken));
    }

    private static async Task<IResult> OpenOwnRequestAsync(Guid? patientId, OpenRequestRequest request, SubjectResolver resolver, PrivacyRequestService requests, CancellationToken cancellationToken)
    {
        var (subject, failure) = await resolver.ResolveAsync(patientId, cancellationToken);
        if (failure is not null)
        {
            return failure;
        }

        return await OpenAsync(requests, subject!.Target, request, cancellationToken);
    }

    private static async Task<IResult> OpenAsync(PrivacyRequestService requests, Patient patient, OpenRequestRequest body, CancellationToken cancellationToken)
    {
        var (opened, failure) = await requests.OpenAsync(patient, body.Type, body.Details, cancellationToken);
        if (failure is not null)
        {
            return failure;
        }

        var response = (await requests.ToResponsesAsync([opened!], cancellationToken))[0];
        return Results.Created($"/api/privacy-requests/{response.Id}", response);
    }

    private static async Task<IResult> DownloadExportAsync(
        Guid id,
        Guid? patientId,
        HttpContext http,
        string? format,
        SubjectResolver resolver,
        PatientsDbContext db,
        ExportService exports,
        CancellationToken cancellationToken)
    {
        var pdf = string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase);
        if (!pdf && format is not null && !string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["format"] = ["Format must be json or pdf."] });
        }

        var (subject, failure) = await resolver.ResolveAsync(patientId, cancellationToken);
        if (failure is not null)
        {
            return failure;
        }

        var targetId = subject!.Target.Id;
        var export = await db.DataExports.FirstOrDefaultAsync(e => e.Id == id && e.PatientId == targetId, cancellationToken);
        if (export is null)
        {
            return Results.NotFound();
        }

        // The file holds the whole record: no browser, proxy or app cache may keep a copy.
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.Pragma = "no-cache";
        var json = await exports.ReadAsync(export, cancellationToken);
        if (json is null)
        {
            return Results.Problem(title: "The export expired. Open a new request.", statusCode: StatusCodes.Status410Gone);
        }

        return pdf
            ? Results.File(ExportPdfRenderer.Render(json), "application/pdf", $"export-{export.Id:N}.pdf")
            : Results.File(System.Text.Encoding.UTF8.GetBytes(json), "application/json", $"export-{export.Id:N}.json");
    }

    private static async Task<IResult> AccessLogAsync(
        Guid? patientId,
        int? page,
        int? pageSize,
        SubjectResolver resolver,
        IAccessLogReader reader,
        IMembershipDirectory members,
        IUnitDirectory units,
        ICurrentUser user,
        IPatientChangeRecorder audit,
        CancellationToken cancellationToken)
    {
        var (subject, failure) = await resolver.ResolveAsync(patientId, cancellationToken);
        if (failure is not null)
        {
            return failure;
        }

        // Fail-closed: the view is recorded before any row is read; if the trail fails, the request fails with no data.
        var viaGuardian = subject!.Own.Id != subject.Target.Id;
        await audit.RecordAsync(
            new PatientChangeEntry(subject.Target.TenantId, user.UserId, user.UnitId, subject.Target.Id, AccessLogViewed, [viaGuardian ? "guardian" : "self"]),
            cancellationToken);

        var size = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
        var number = Math.Clamp(page ?? 1, 1, MaxPage);
        var tenantId = subject.Target.TenantId;
        var rows = await reader.ListAsync(subject.Target.Id, (number - 1) * size, size, cancellationToken);

        var userIds = rows.Items.Where(r => r.UserId is not null).Select(r => r.UserId!.Value).Distinct().ToList();
        var unitIds = rows.Items.Where(r => r.UnitId is not null).Select(r => r.UnitId!.Value).Distinct().ToList();
        var names = await members.FindNamesAsync(tenantId, userIds, cancellationToken);
        var roles = await members.FindRolesAsync(tenantId, userIds, cancellationToken);
        var unitNames = (await units.FindUnitsAsync(tenantId, unitIds, cancellationToken)).ToDictionary(unit => unit.Id, unit => unit.Name);

        var items = rows.Items.Select(row =>
        {
            var mine = row.UserId is not null && row.UserId == user.UserId;
            var held = roles.Where(r => r.UserId == row.UserId).ToList();
            var role = mine ? "patient" : (held.FirstOrDefault(r => r.UnitId == row.UnitId) ?? held.FirstOrDefault())?.Role.ToString().ToLowerInvariant();
            return new AccessLogItem(
                row.OccurredAt,
                row.UnitId,
                row.UnitId is { } unitId ? unitNames.GetValueOrDefault(unitId) : null,
                role,
                row.UserId is { } userId ? names.GetValueOrDefault(userId) : null,
                row.Kind,
                row.Resource,
                row.Action);
        }).ToList();
        return Results.Ok(new AccessLogPage(number, size, rows.Total, items));
    }

    // ---- desk ---------------------------------------------------------------------------------------------------

    private static async Task<IResult> LinkAccountAsync(
        Guid id,
        AccountLinkRequest request,
        PatientsDbContext db,
        IAccountDirectory accounts,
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

        var email = PatientMapper.Clean(request.Email);
        if (email is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["email"] = ["E-mail is required."] });
        }

        if (patient.AnonymizedAt is not null)
        {
            return Results.Problem(title: "The patient was anonymized.", statusCode: StatusCodes.Status409Conflict);
        }

        if (patient.Email is null || !string.Equals(patient.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            return Results.Problem(title: "The e-mail of the account must equal the e-mail of the patient record.", statusCode: StatusCodes.Status409Conflict);
        }

        if (await accounts.FindIdByVerifiedEmailAsync(email, cancellationToken) is not { } accountId)
        {
            return Results.Problem(title: "No account with this verified e-mail.", statusCode: StatusCodes.Status404NotFound);
        }

        if (patient.UserId == accountId)
        {
            return Results.Ok(new AccountLinkResponse(patient.Id, accountId));
        }

        if (patient.UserId is not null || await db.Patients.AnyAsync(p => p.UserId == accountId, cancellationToken))
        {
            return Results.Problem(title: "The patient or the account is already linked.", statusCode: StatusCodes.Status409Conflict);
        }

        patient.UserId = accountId;
        patient.UpdatedAt = clock.GetUtcNow();
        patient.UpdatedBy = user.UserId;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Problem(title: "The patient or the account is already linked.", statusCode: StatusCodes.Status409Conflict);
        }

        await audit.RecordAsync(new PatientChangeEntry(patient.TenantId, user.UserId, user.UnitId, patient.Id, "account_linked", ["user_id"]), cancellationToken);
        return Results.Ok(new AccountLinkResponse(patient.Id, accountId));
    }

    private static async Task<IResult> OpenAtDeskAsync(Guid id, OpenRequestRequest request, PatientsDbContext db, PrivacyRequestService requests, CancellationToken cancellationToken)
    {
        var patient = await db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return patient is null ? Results.NotFound() : await OpenAsync(requests, patient, request, cancellationToken);
    }

    private static async Task<IResult> ListRequestsAsync(string? status, int? page, int? pageSize, PatientsDbContext db, PrivacyRequestService requests, CancellationToken cancellationToken)
    {
        if (status is not null && status is not (DataSubjectRequest.Open or DataSubjectRequest.Done or DataSubjectRequest.Rejected))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["Status must be open, done or rejected."] });
        }

        var size = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
        var number = Math.Clamp(page ?? 1, 1, MaxPage);
        var query = db.DataSubjectRequests.AsNoTracking().AsQueryable();
        if (status is not null)
        {
            query = query.Where(r => r.Status == status);
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(r => r.DueAt).ThenBy(r => r.Id).Skip((number - 1) * size).Take(size).ToListAsync(cancellationToken);
        return Results.Ok(new PrivacyRequestPage(number, size, total, await requests.ToResponsesAsync(rows, cancellationToken)));
    }

    private static async Task<IResult> ResolveAsync(
        Guid id,
        ResolveRequestRequest body,
        HttpContext http,
        PatientsDbContext db,
        PrivacyRequestService requests,
        ErasureService erasure,
        IUserAccess access,
        IAccessDeniedRecorder denied,
        ICurrentUser user,
        TimeProvider clock,
        IPatientChangeRecorder audit,
        CancellationToken cancellationToken)
    {
        var request = await db.DataSubjectRequests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (request is null)
        {
            return Results.NotFound();
        }

        if (request.Type == DataSubjectRequest.Erasure && !(await access.GetPermissionsAsync(cancellationToken)).Contains(Permissions.PrivacyErase))
        {
            await denied.RecordAsync(AccessDeniedEntryFactory.From(http, user.TenantId, user.UserId, user.UnitId, Permissions.PrivacyErase), cancellationToken);
            return Results.Problem(title: "Forbidden", statusCode: StatusCodes.Status403Forbidden);
        }

        if (request.Status != DataSubjectRequest.Open)
        {
            return AlreadyClosed();
        }

        var response = PatientMapper.Clean(body.Response);
        if (request.Type == DataSubjectRequest.Erasure)
        {
            if (body.Confirm != true)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["confirm"] = ["Erasure is irreversible. Send confirm=true."] });
            }

            try
            {
                await erasure.EraseAsync(request.PatientId, request, cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return AlreadyClosed();
            }
        }
        else
        {
            if (response is null || response.Length > MaxResponseLength)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["response"] = [$"Answer the subject with up to {MaxResponseLength} characters."] });
            }

            request.Status = DataSubjectRequest.Done;
            request.ResolvedAt = clock.GetUtcNow();
            request.ResolvedBy = user.UserId;
            request.Response = response;
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return AlreadyClosed();
            }

            await audit.RecordAsync(new PatientChangeEntry(request.TenantId, user.UserId, user.UnitId, request.PatientId, "privacy_request_resolved", [request.Type]), cancellationToken);
        }

        return Results.Ok((await requests.ToResponsesAsync([request], cancellationToken))[0]);
    }

    private static async Task<IResult> RejectAsync(
        Guid id,
        RejectRequestRequest body,
        PatientsDbContext db,
        PrivacyRequestService requests,
        ICurrentUser user,
        TimeProvider clock,
        IPatientChangeRecorder audit,
        CancellationToken cancellationToken)
    {
        var request = await db.DataSubjectRequests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (request is null)
        {
            return Results.NotFound();
        }

        if (request.Status != DataSubjectRequest.Open)
        {
            return AlreadyClosed();
        }

        var response = PatientMapper.Clean(body.Response);
        if (response is null || response.Length > MaxResponseLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["response"] = [$"Give the reason in up to {MaxResponseLength} characters."] });
        }

        request.Status = DataSubjectRequest.Rejected;
        request.ResolvedAt = clock.GetUtcNow();
        request.ResolvedBy = user.UserId;
        request.Response = response;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return AlreadyClosed();
        }

        await audit.RecordAsync(new PatientChangeEntry(request.TenantId, user.UserId, user.UnitId, request.PatientId, "privacy_request_rejected", [request.Type]), cancellationToken);
        return Results.Ok((await requests.ToResponsesAsync([request], cancellationToken))[0]);
    }

    private static IResult AlreadyClosed() => Results.Problem(title: "The request is already closed.", statusCode: StatusCodes.Status409Conflict);
}
