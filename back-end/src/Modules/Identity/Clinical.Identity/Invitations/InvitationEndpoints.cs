using System.Net.Mail;
using Clinical.Identity.Authentication;
using Clinical.Identity.Contracts;
using Clinical.Identity.Endpoints;
using Clinical.Identity.Persistence;
using Clinical.Notifications.Contracts;
using Clinical.Organizations.Contracts;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Clinical.Identity.Invitations;

internal static class InvitationEndpoints
{
    private const string NotFoundTitle = "Invitation not found";

    public static IEndpointRouteBuilder MapInvitationEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/invitations").WithTags("Invitations");

        group.MapPost("/", CreateAsync).RequirePermission(Permissions.InvitationsManage)
            .Produces<InvitationResponse>(StatusCodes.Status201Created).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status409Conflict);
        group.MapGet("/", ListAsync).RequirePermission(Permissions.InvitationsManage)
            .Produces<IReadOnlyList<InvitationResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);
        group.MapPost("/{id:guid}/resend", ResendAsync).RequirePermission(Permissions.InvitationsManage)
            .Produces<InvitationResponse>().ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("/{id:guid}/revoke", RevokeAsync).RequirePermission(Permissions.InvitationsManage)
            .Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/accept/{token}", PreviewAsync).AllowAnonymous().RequireRateLimiting(AuthEndpointNames.InvitationAcceptLimit)
            .Produces<InvitationPreviewResponse>().ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapPost("/accept", AcceptAsync).AllowAnonymous().RequireRateLimiting(AuthEndpointNames.InvitationAcceptLimit)
            .Produces<AcceptInvitationResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status429TooManyRequests);
        return routes;
    }

    public static string RoleName(TeamRole role) => role.ToString().ToLowerInvariant();

    public static string Mask(string email)
    {
        var at = email.IndexOf('@', StringComparison.Ordinal);
        return at <= 0 ? "***" : $"{email[0]}***{email[at..]}";
    }

    private static async Task<IResult> CreateAsync(
        CreateInvitationRequest request,
        IdentityDbContext db,
        UserManager<AppUser> users,
        IUnitDirectory units,
        INotificationOutbox outbox,
        ICurrentUser current,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var tenantId = current.TenantId!.Value;
        var email = request.Email?.Trim().ToLowerInvariant();
        var errors = new Dictionary<string, string[]>();
        if (!IsEmail(email))
        {
            errors["email"] = ["Email is invalid."];
        }

        if (!Enum.TryParse<TeamRole>(request.Role, true, out var role) || !Enum.IsDefined(role))
        {
            errors["role"] = ["Role must be secretary, clinician or admin."];
        }

        var unit = First(await units.FindUnitsAsync(tenantId, [request.UnitId], cancellationToken));
        if (unit is not { IsActive: true })
        {
            errors["unitId"] = ["Unit not found or inactive."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (await db.Invitations.AnyAsync(i => i.UnitId == request.UnitId && i.Email == email && i.Role == role && i.Status == InvitationStatus.Pending, cancellationToken)
            || await AlreadyMemberAsync(db, users, request.UnitId, email!, role, cancellationToken))
        {
            return Conflict("invitation-duplicate", "This person already has this role in the unit or a pending invitation.");
        }

        var now = clock.GetUtcNow();
        var token = InvitationTokens.New(tenantId);
        var invitation = new Invitation
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            UnitId = request.UnitId,
            Email = email!,
            Role = role,
            TokenHash = InvitationTokens.Hash(token),
            Status = InvitationStatus.Pending,
            ExpiresAt = now.AddDays(Invitation.ValidDays),
            InvitedBy = current.UserId!.Value,
            CreatedAt = now,
            UpdatedAt = now,
        };

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            db.Invitations.Add(invitation);
            await db.SaveChangesAsync(cancellationToken);
            await EnqueueAsync(outbox, transaction.GetDbTransaction(), units, invitation, unit!.Name, token, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("invitation-duplicate", "This person already has a pending invitation.");
        }

        return Results.Created($"/api/invitations/{invitation.Id}", ToResponse(invitation, unit!.Name, now));
    }

    private static async Task<IResult> ListAsync(
        IdentityDbContext db,
        IUnitDirectory units,
        ICurrentUser current,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var rows = await db.Invitations.AsNoTracking().OrderByDescending(i => i.CreatedAt).ThenByDescending(i => i.Id).ToListAsync(cancellationToken);
        var names = await UnitNamesAsync(units, current.TenantId!.Value, rows.Select(r => r.UnitId), cancellationToken);
        var now = clock.GetUtcNow();
        return Results.Ok(rows.Select(r => ToResponse(r, names.GetValueOrDefault(r.UnitId, string.Empty), now)).ToList());
    }

    private static async Task<IResult> ResendAsync(
        Guid id,
        IdentityDbContext db,
        IUnitDirectory units,
        INotificationOutbox outbox,
        ICurrentUser current,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var tenantId = current.TenantId!.Value;
        var invitation = await db.Invitations.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (invitation is null)
        {
            return Results.NotFound();
        }

        if (invitation.Status != InvitationStatus.Pending)
        {
            return Conflict("invitation-not-pending", "Only pending invitations can be resent.");
        }

        var unit = First(await units.FindUnitsAsync(tenantId, [invitation.UnitId], cancellationToken));
        if (unit is not { IsActive: true })
        {
            return Conflict("invitation-unit-inactive", "The unit is inactive.");
        }

        var now = clock.GetUtcNow();
        var oldKey = DedupKey(invitation.TokenHash);
        var token = InvitationTokens.New(tenantId);
        invitation.TokenHash = InvitationTokens.Hash(token);
        invitation.ExpiresAt = now.AddDays(Invitation.ValidDays);
        invitation.UpdatedAt = now;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await outbox.DiscardAsync(transaction.GetDbTransaction(), [oldKey], cancellationToken);
        await EnqueueAsync(outbox, transaction.GetDbTransaction(), units, invitation, unit.Name, token, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(ToResponse(invitation, unit.Name, now));
    }

    private static async Task<IResult> RevokeAsync(
        Guid id,
        IdentityDbContext db,
        INotificationOutbox outbox,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var invitation = await db.Invitations.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (invitation is null)
        {
            return Results.NotFound();
        }

        if (invitation.Status == InvitationStatus.Accepted)
        {
            return Conflict("invitation-accepted", "An accepted invitation cannot be revoked.");
        }

        if (invitation.Status == InvitationStatus.Revoked)
        {
            return Results.NoContent();
        }

        invitation.Status = InvitationStatus.Revoked;
        invitation.UpdatedAt = clock.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await outbox.DiscardAsync(transaction.GetDbTransaction(), [DedupKey(invitation.TokenHash)], cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> PreviewAsync(
        string token,
        IdentityDbContext db,
        UserManager<AppUser> users,
        TenantContext tenantContext,
        IUnitDirectory units,
        IOrganizationStatus organizations,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var invitation = await FindUsableAsync(token, db, tenantContext, units, organizations, clock, cancellationToken);
        if (invitation is null)
        {
            return NotFound();
        }

        var (row, unitName, organizationName) = invitation.Value;
        var exists = await users.FindByEmailAsync(row.Email) is not null;
        return Results.Ok(new InvitationPreviewResponse(organizationName, unitName, RoleName(row.Role), Mask(row.Email), exists));
    }

    private static async Task<IResult> AcceptAsync(
        AcceptInvitationRequest request,
        IdentityDbContext db,
        UserManager<AppUser> users,
        TenantContext tenantContext,
        IUnitDirectory units,
        IOrganizationStatus organizations,
        IPatientAccountLinks patientLinks,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var token = request.Token?.Trim();
        if (string.IsNullOrEmpty(token))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["token"] = ["Token is required."] });
        }

        var found = await FindUsableAsync(token, db, tenantContext, units, organizations, clock, cancellationToken);
        if (found is null)
        {
            return NotFound();
        }

        var invitation = found.Value.Invitation;
        var existing = await users.FindByEmailAsync(invitation.Email);
        if (existing is { IsPlatformAdmin: true })
        {
            return NotFound(); // The super admin never holds a unit role (and so never reads clinical data).
        }

        if (existing is not null)
        {
            // A patient account has no team role (identity-access spec). The self read policy needs the user in scope.
            tenantContext.UserId = existing.Id;
            if ((await patientLinks.FindTenantIdsAsync(existing.Id, cancellationToken)).Count > 0)
            {
                return Conflict("invitation-patient-account", "This account is linked to a patient record and cannot join a team.");
            }
        }

        var name = request.Name?.Trim();
        if (existing is null)
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(name) || name.Length > 200)
            {
                errors["name"] = ["Name is required (up to 200 characters)."];
            }

            if (string.IsNullOrEmpty(request.Password))
            {
                errors["password"] = ["Password is required."];
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }
        }

        var now = clock.GetUtcNow();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            // The conditional update is the atomic claim: a second accept of the same invitation affects no row.
            var claimed = await db.Invitations
                .Where(i => i.Id == invitation.Id && i.Status == InvitationStatus.Pending && i.ExpiresAt > now)
                .ExecuteUpdateAsync(set => set.SetProperty(i => i.Status, InvitationStatus.Accepted).SetProperty(i => i.AcceptedAt, now).SetProperty(i => i.UpdatedAt, now), cancellationToken);
            if (claimed == 0)
            {
                return NotFound();
            }

            var user = existing;
            if (user is null)
            {
                user = new AppUser
                {
                    Id = Guid.NewGuid(),
                    UserName = invitation.Email,
                    Email = invitation.Email,
                    EmailConfirmed = true, // The link reached this address.
                    FullName = name!,
                    CreatedAt = now,
                };
                var created = await users.CreateAsync(user, request.Password!);
                if (!created.Succeeded)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    var duplicate = created.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName");
                    return duplicate
                        ? Conflict("invitation-retry", "Try again.")
                        : Results.ValidationProblem(new Dictionary<string, string[]> { ["password"] = [.. created.Errors.Select(e => e.Description)] });
                }
            }

            await db.Invitations.Where(i => i.Id == invitation.Id).ExecuteUpdateAsync(set => set.SetProperty(i => i.AcceptedBy, user.Id), cancellationToken);
            var hasRole = await db.UnitMemberships.AnyAsync(
                m => m.TenantId == invitation.TenantId && m.UnitId == invitation.UnitId && m.UserId == user.Id && m.Role == invitation.Role, cancellationToken);
            if (!hasRole)
            {
                db.UnitMemberships.Add(new UnitMembership
                {
                    Id = Guid.CreateVersion7(),
                    TenantId = invitation.TenantId,
                    UnitId = invitation.UnitId,
                    UserId = user.Id,
                    Role = invitation.Role,
                    CreatedAt = now,
                });
                await db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(new AcceptInvitationResponse(existing is null));
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("invitation-retry", "Try again.");
        }
    }

    /// <summary>
    /// Finds a pending, unexpired invitation by token without a session: binds the tenant named by the token prefix, then reads
    /// under RLS as <c>clinical_app</c>. Any failure (format, hash, status, expiry, inactive unit, suspended organization) is the same null.
    /// </summary>
    private static async Task<(Invitation Invitation, string UnitName, string OrganizationName)?> FindUsableAsync(
        string token,
        IdentityDbContext db,
        TenantContext tenantContext,
        IUnitDirectory units,
        IOrganizationStatus organizations,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (InvitationTokens.TenantOf(token) is not { } tenantId)
        {
            return null;
        }

        tenantContext.TenantId = tenantId;
        var hash = InvitationTokens.Hash(token);
        var now = clock.GetUtcNow();
        var invitation = await db.Invitations.AsNoTracking()
            .FirstOrDefaultAsync(i => i.TokenHash == hash && i.Status == InvitationStatus.Pending && i.ExpiresAt > now, cancellationToken);
        if (invitation is null || await organizations.IsSuspendedAsync(tenantId, cancellationToken))
        {
            return null;
        }

        var unit = First(await units.FindUnitsAsync(tenantId, [invitation.UnitId], cancellationToken));
        var organization = First(await units.FindOrganizationsAsync([tenantId], cancellationToken));
        return unit is { IsActive: true } && organization is not null ? (invitation, unit.Name, organization.Name) : null;
    }

    private static async Task<bool> AlreadyMemberAsync(IdentityDbContext db, UserManager<AppUser> users, Guid unitId, string email, TeamRole role, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(email);
        return user is not null
            && (user.IsPlatformAdmin || await db.UnitMemberships.AnyAsync(m => m.UnitId == unitId && m.UserId == user.Id && m.Role == role, cancellationToken));
    }

    private static async Task EnqueueAsync(
        INotificationOutbox outbox,
        System.Data.Common.DbTransaction transaction,
        IUnitDirectory units,
        Invitation invitation,
        string unitName,
        string token,
        CancellationToken cancellationToken)
    {
        var organization = First(await units.FindOrganizationsAsync([invitation.TenantId], cancellationToken));
        await outbox.EnqueueAsync(
            transaction,
            invitation.TenantId,
            new OutboxMessage(
                NotificationTypes.TeamInvitation,
                null,
                null,
                new Dictionary<string, string>
                {
                    [NotificationPayload.Email] = invitation.Email,
                    [NotificationPayload.Token] = token,
                    [NotificationPayload.OrganizationName] = organization?.Name ?? string.Empty,
                    [NotificationPayload.UnitName] = unitName,
                    [NotificationPayload.Role] = RoleName(invitation.Role),
                },
                DedupKey: DedupKey(invitation.TokenHash)),
            cancellationToken);
    }

    private static T? First<T>(IReadOnlyList<T> list) where T : class => list.Count > 0 ? list[0] : null;

    private static string DedupKey(string tokenHash) => $"team-invite:{tokenHash}";

    private static async Task<Dictionary<Guid, string>> UnitNamesAsync(IUnitDirectory units, Guid tenantId, IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var distinct = ids.Distinct().ToList();
        return distinct.Count == 0
            ? []
            : (await units.FindUnitsAsync(tenantId, distinct, cancellationToken)).ToDictionary(u => u.Id, u => u.Name);
    }

    private static InvitationResponse ToResponse(Invitation row, string unitName, DateTimeOffset now) =>
        new(row.Id, row.Email, RoleName(row.Role), row.UnitId, unitName, row.StatusAt(now), row.ExpiresAt, row.CreatedAt);

    private static IResult Conflict(string code, string title) =>
        Results.Problem(statusCode: StatusCodes.Status409Conflict, title: title, extensions: new Dictionary<string, object?> { ["code"] = code });

    private static IResult NotFound() => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: NotFoundTitle);

    private static bool IsEmail(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 256 && MailAddress.TryCreate(value, out var parsed) && parsed.Address == value;
}
