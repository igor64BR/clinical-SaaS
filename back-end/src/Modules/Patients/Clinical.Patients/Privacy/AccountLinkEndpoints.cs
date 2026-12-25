using System.Security.Cryptography;
using System.Text;
using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Notifications.Contracts;
using Clinical.Organizations.Contracts;
using Clinical.Patients.Persistence;
using Clinical.Patients.Registry;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Clinical.Patients.Privacy;

/// <summary>
/// Account to patient link in two steps: the desk asks, the account confirms with the single-use token sent to its verified
/// e-mail. Until then the account has no subject access (<c>privacy.self</c>) to the record.
/// </summary>
public static class AccountLinkEndpoints
{
    private const string None = "none";

    public static IEndpointRouteBuilder MapAccountLinkEndpoints(this IEndpointRouteBuilder routes)
    {
        var desk = routes.MapGroup("/api/patients/{id:guid}/account-link").WithTags("Privacy");
        desk.MapGet("/", GetAsync).RequirePermission(Permissions.PrivacyRequestsManage)
            .Produces<AccountLinkResponse>().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);
        desk.MapPost("/", RequestAsync).RequirePermission(Permissions.PrivacyRequestsManage)
            .Produces<AccountLinkResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        desk.MapDelete("/", UnlinkAtDeskAsync).RequirePermission(Permissions.PrivacyRequestsManage)
            .Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound);

        var me = routes.MapGroup("/api/me/account-link").WithTags("Privacy");
        me.MapPost("/confirm", ConfirmAsync).RequirePermission(Permissions.Authenticated).AllowWithoutTenant()
            .Produces<AccountLinkConfirmResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        me.MapDelete("/", UnlinkOwnAsync).RequirePermission(Permissions.PrivacySelf)
            .Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);
        return routes;
    }

    public static string HashToken(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static async Task<IResult> GetAsync(Guid id, PatientsDbContext db, CancellationToken cancellationToken)
    {
        var patient = await db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (patient is null)
        {
            return Results.NotFound();
        }

        var link = await db.AccountLinks.AsNoTracking().FirstOrDefaultAsync(l => l.PatientId == id, cancellationToken);
        return Results.Ok(StateOf(patient, link));
    }

    private static AccountLinkResponse StateOf(Patient patient, PatientAccountLink? link) =>
        patient.UserId is not null ? new AccountLinkResponse(patient.Id, PatientAccountLink.Active, null)
        : link is { Status: PatientAccountLink.Pending } ? new AccountLinkResponse(patient.Id, PatientAccountLink.Pending, link.ExpiresAt)
        : new AccountLinkResponse(patient.Id, None, null);

    private static async Task<IResult> RequestAsync(
        Guid id,
        AccountLinkRequest request,
        PatientsDbContext db,
        IAccountDirectory accounts,
        IUnitDirectory units,
        INotificationOutbox outbox,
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

        var link = await db.AccountLinks.FirstOrDefaultAsync(l => l.PatientId == id, cancellationToken);
        if (patient.UserId == accountId)
        {
            return Results.Ok(StateOf(patient, link));
        }

        if (patient.UserId is not null || await db.Patients.AnyAsync(p => p.UserId == accountId, cancellationToken))
        {
            return Results.Problem(title: "The patient or the account is already linked.", statusCode: StatusCodes.Status409Conflict);
        }

        var now = clock.GetUtcNow();
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        if (link is null)
        {
            link = new PatientAccountLink { Id = Guid.CreateVersion7(), TenantId = patient.TenantId, PatientId = patient.Id };
            db.AccountLinks.Add(link);
        }

        // A new request replaces the previous token: only the last e-mail works.
        link.AccountId = accountId;
        link.Status = PatientAccountLink.Pending;
        link.TokenHash = HashToken(token);
        link.ExpiresAt = now.AddHours(PatientAccountLink.ValidHours);
        link.CreatedAt = now;
        link.CreatedBy = user.UserId!.Value;
        link.ConfirmedAt = null;

        var organizations = await units.FindOrganizationsAsync([patient.TenantId], cancellationToken);
        var organization = organizations.Count > 0 ? organizations[0].Name : string.Empty;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await outbox.EnqueueAsync(
                transaction.GetDbTransaction(),
                patient.TenantId,
                new OutboxMessage(
                    NotificationTypes.PatientAccountLink,
                    null,
                    null,
                    new Dictionary<string, string>
                    {
                        [NotificationPayload.Email] = patient.Email,
                        [NotificationPayload.Token] = token,
                        [NotificationPayload.OrganizationName] = organization,
                    },
                    DedupKey: $"account-link:{link.TokenHash}"),
                cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Problem(title: "A link request for this patient is already in progress.", statusCode: StatusCodes.Status409Conflict);
        }

        await audit.RecordAsync(new PatientChangeEntry(patient.TenantId, user.UserId, user.UnitId, patient.Id, "account_link_requested", ["user_id"]), cancellationToken);
        return Results.Ok(new AccountLinkResponse(patient.Id, PatientAccountLink.Pending, link.ExpiresAt));
    }

    private static async Task<IResult> ConfirmAsync(
        AccountLinkConfirmRequest request,
        PatientsDbContext db,
        TenantContext tenantContext,
        ICurrentUser user,
        IPatientChangeRecorder audit,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (user.UserId is not { } userId)
        {
            return Results.Unauthorized();
        }

        var token = request.Token?.Trim();
        if (string.IsNullOrEmpty(token) || token.Length > 200)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["token"] = ["Token is required."] });
        }

        // The self read policy shows the account its own links in every organization; the hash must also match.
        var hash = HashToken(token);
        var now = clock.GetUtcNow();
        var found = await db.AccountLinks.AsNoTracking().IgnoreQueryFilters()
            .Where(l => l.TokenHash == hash && l.AccountId == userId && l.Status == PatientAccountLink.Pending)
            .Select(l => new { l.Id, l.TenantId })
            .FirstOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return Results.NotFound();
        }

        // Trusted: the row belongs to this account and the token proves it read the e-mail. The next connection is bound to that organization.
        tenantContext.TenantId = found.TenantId;
        var link = await db.AccountLinks.FirstOrDefaultAsync(l => l.Id == found.Id && l.TokenHash == hash, cancellationToken);
        if (link is null || link.ExpiresAt <= now)
        {
            return Results.NotFound();
        }

        var patient = await db.Patients.FirstOrDefaultAsync(p => p.Id == link.PatientId, cancellationToken);
        if (patient is null || patient.AnonymizedAt is not null || patient.UserId is not null)
        {
            return Results.NotFound();
        }

        if (await db.Patients.AnyAsync(p => p.UserId == userId, cancellationToken))
        {
            return Results.Problem(title: "The account is already linked to another patient of this organization.", statusCode: StatusCodes.Status409Conflict);
        }

        patient.UserId = userId;
        patient.UpdatedAt = now;
        patient.UpdatedBy = userId;
        link.Status = PatientAccountLink.Active;
        link.TokenHash = null;
        link.ConfirmedAt = now;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Problem(title: "The account is already linked to another patient of this organization.", statusCode: StatusCodes.Status409Conflict);
        }

        await audit.RecordAsync(new PatientChangeEntry(patient.TenantId, userId, null, patient.Id, "account_linked", ["user_id"]), cancellationToken);
        return Results.Ok(new AccountLinkConfirmResponse(patient.Id, patient.TenantId));
    }

    private static async Task<IResult> UnlinkAtDeskAsync(Guid id, PatientsDbContext db, ICurrentUser user, IPatientChangeRecorder audit, TimeProvider clock, CancellationToken cancellationToken)
    {
        var patient = await db.Patients.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return patient is null ? Results.NotFound() : await UnlinkAsync(db, patient, user, audit, clock, cancellationToken);
    }

    private static async Task<IResult> UnlinkOwnAsync(PatientsDbContext db, ICurrentUser user, IPatientChangeRecorder audit, TimeProvider clock, CancellationToken cancellationToken)
    {
        var userId = user.UserId;
        var patient = await db.Patients.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        return patient is null ? Results.Forbid() : await UnlinkAsync(db, patient, user, audit, clock, cancellationToken);
    }

    private static async Task<IResult> UnlinkAsync(PatientsDbContext db, Patient patient, ICurrentUser user, IPatientChangeRecorder audit, TimeProvider clock, CancellationToken cancellationToken)
    {
        var links = await db.AccountLinks.Where(l => l.PatientId == patient.Id).ToListAsync(cancellationToken);
        if (patient.UserId is null && links.Count == 0)
        {
            return Results.NotFound();
        }

        db.AccountLinks.RemoveRange(links);
        if (patient.UserId is not null)
        {
            patient.UserId = null;
            patient.UpdatedAt = clock.GetUtcNow();
            patient.UpdatedBy = user.UserId;
        }

        await db.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync(new PatientChangeEntry(patient.TenantId, user.UserId, user.UnitId, patient.Id, "account_unlinked", ["user_id"]), cancellationToken);
        return Results.NoContent();
    }
}
