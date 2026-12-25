using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Notifications.Contracts;
using Clinical.Organizations.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Clinical.Organizations.Platform;

/// <summary>Writes of the super admin on organizations. Runs as <c>clinical_app</c>; reads live in the Platform module.</summary>
public static partial class PlatformOrganizationEndpoints
{
    public const int InviteHours = 72;
    public const int MinReasonLength = 10;
    public const int MaxReasonLength = 500;

    public static IEndpointRouteBuilder MapPlatformOrganizationWriteEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/platform/organizations").WithTags("Platform");

        group.MapPost("/", CreateAsync)
            .RequirePermission(Permissions.PlatformOrganizationsManage)
            .AllowWithoutTenant()
            .Produces<CreatedOrganizationResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/suspend", SuspendAsync)
            .RequirePermission(Permissions.PlatformOrganizationsManage)
            .AllowWithoutTenant()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/reactivate", ReactivateAsync)
            .RequirePermission(Permissions.PlatformOrganizationsManage)
            .AllowWithoutTenant()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return routes;
    }

    private static async Task<IResult> CreateAsync(
        CreateOrganizationRequest request,
        HttpContext http,
        OrganizationsDbContext db,
        TenantContext tenantContext,
        INotificationOutbox outbox,
        IPlatformAccessRecorder recorder,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var legalName = request.LegalName?.Trim();
        var cnpj = Cnpj.Normalize(request.Cnpj);
        var slug = request.Slug?.Trim();
        var email = request.AdminEmail?.Trim();
        if (string.IsNullOrWhiteSpace(legalName) || legalName.Length > 200)
        {
            errors["legalName"] = ["Legal name is required (up to 200 characters)."];
        }

        if (cnpj is null)
        {
            errors["cnpj"] = ["CNPJ is invalid."];
        }

        if (slug is null || !SlugPattern().IsMatch(slug))
        {
            errors["slug"] = ["Slug must have 3 to 60 lowercase letters, digits or hyphens."];
        }

        if (!IsEmail(email))
        {
            errors["adminEmail"] = ["Admin e-mail is invalid."];
        }

        var name = string.IsNullOrWhiteSpace(request.Name) ? legalName : request.Name.Trim();
        if (name is { Length: > 200 })
        {
            errors["name"] = ["Name is too long (up to 200 characters)."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (await db.Tenants.AnyAsync(tenant => tenant.Cnpj == cnpj || tenant.Slug == slug, cancellationToken))
        {
            return Conflict();
        }

        var now = clock.GetUtcNow();
        var tenantId = Guid.CreateVersion7();
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        var invite = new AdminInvitation
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Email = email!,
            TokenHash = HashToken(token),
            ExpiresAt = now.AddHours(InviteHours),
            CreatedAt = now,
        };

        // Row security binds the invite and the outbox row to the new tenant; the connection opens after this line.
        tenantContext.TenantId = tenantId;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            db.Tenants.Add(new Tenant
            {
                Id = tenantId,
                Name = name!,
                LegalName = legalName!,
                Cnpj = cnpj,
                Slug = slug!,
                Status = TenantStatus.Active,
                CreatedAt = now,
            });
            db.AdminInvitations.Add(invite);
            await db.SaveChangesAsync(cancellationToken);
            await outbox.EnqueueAsync(
                transaction.GetDbTransaction(),
                tenantId,
                new OutboxMessage(
                    NotificationTypes.OrganizationAdminInvite,
                    null,
                    null,
                    new Dictionary<string, string>
                    {
                        [NotificationPayload.Email] = email!,
                        [NotificationPayload.Token] = token,
                        [NotificationPayload.OrganizationName] = name!,
                    },
                    DedupKey: $"org-invite:{invite.Id}"),
                cancellationToken);
            http.SetTarget(tenantId);
            await http.RecordWriteAsync(recorder, transaction.GetDbTransaction(), StatusCodes.Status201Created, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict();
        }

        return Results.Created(
            $"/api/platform/organizations/{tenantId}",
            new CreatedOrganizationResponse(tenantId, name!, legalName!, cnpj!, slug!, TenantStatus.Active, email!, invite.ExpiresAt));
    }

    private static Task<IResult> SuspendAsync(Guid id, SuspensionRequest request, HttpContext http, OrganizationsDbContext db, IPlatformAccessRecorder recorder, TimeProvider clock, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, request, http, db, recorder, TenantStatus.Active, tenant =>
        {
            tenant.Status = TenantStatus.Suspended;
            tenant.SuspendedAt = clock.GetUtcNow();
        }, cancellationToken);

    private static Task<IResult> ReactivateAsync(Guid id, SuspensionRequest request, HttpContext http, OrganizationsDbContext db, IPlatformAccessRecorder recorder, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, request, http, db, recorder, TenantStatus.Suspended, tenant =>
        {
            tenant.Status = TenantStatus.Active;
            tenant.SuspendedAt = null;
        }, cancellationToken);

    private static async Task<IResult> ChangeStatusAsync(
        Guid id,
        SuspensionRequest request,
        HttpContext http,
        OrganizationsDbContext db,
        IPlatformAccessRecorder recorder,
        string requiredStatus,
        Action<Tenant> apply,
        CancellationToken cancellationToken)
    {
        http.SetTarget(id);
        var reason = request.Reason?.Trim();
        http.SetReason(reason);
        if (reason is null || reason.Length < MinReasonLength || reason.Length > MaxReasonLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["reason"] = [$"Reason must have {MinReasonLength} to {MaxReasonLength} characters."],
            });
        }

        // The status change and its audit row commit together: a failed audit leaves the organization untouched.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var tenant = await db.Tenants.FirstOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (tenant is null)
        {
            return Results.NotFound();
        }

        if (tenant.Status != requiredStatus)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Organization is not in the expected status");
        }

        apply(tenant);
        await db.SaveChangesAsync(cancellationToken);
        await http.RecordWriteAsync(recorder, transaction.GetDbTransaction(), StatusCodes.Status204NoContent, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static IResult Conflict() =>
        Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "CNPJ or slug already in use");

    private static string HashToken(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static bool IsEmail(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 320 && MailAddress.TryCreate(value, out var parsed) && parsed.Address == value;

    [GeneratedRegex("^(?=.{3,60}$)[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugRegex();

    private static Regex SlugPattern() => SlugRegex();
}
