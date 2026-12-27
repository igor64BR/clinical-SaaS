using Clinical.Identity.Contracts;
using Clinical.Scheduling.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Scheduling.Policy;

/// <param name="SelfBookingMode"><c>Confirmed</c> or <c>AwaitingConfirmation</c>.</param>
/// <param name="MinNoticeHours">0 to 168.</param>
public sealed record UnitPolicyRequest(string? SelfBookingMode, int? MinNoticeHours);

public sealed record UnitPolicyResponse(Guid UnitId, string SelfBookingMode, int MinNoticeHours);

public static class UnitPolicyEndpoints
{
    public static IEndpointRouteBuilder MapSchedulingPolicyEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/scheduling/units/{unitId:guid}/policy").WithTags("Scheduling");

        group.MapGet("/", GetAsync)
            .RequireAnyPermission(Permissions.SchedulingRead, Permissions.UnitsManage)
            .Produces<UnitPolicyResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/", PutAsync)
            .RequirePermission(Permissions.UnitsManage)
            .Produces<UnitPolicyResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return routes;
    }

    /// <summary>Policy of a unit with the defaults when the unit never saved one.</summary>
    internal static async Task<UnitPolicy> LoadAsync(SchedulingDbContext db, Guid unitId, CancellationToken cancellationToken) =>
        await db.UnitPolicies.AsNoTracking().FirstOrDefaultAsync(policy => policy.UnitId == unitId, cancellationToken)
        ?? new UnitPolicy { UnitId = unitId };

    private static async Task<IResult> GetAsync(Guid unitId, SchedulingAccess access, SchedulingDbContext db, CancellationToken cancellationToken)
    {
        if (await access.ResolveAdministeredUnitAsync(unitId, cancellationToken) is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(ToResponse(await LoadAsync(db, unitId, cancellationToken)));
    }

    private static async Task<IResult> PutAsync(Guid unitId, UnitPolicyRequest request, SchedulingAccess access, SchedulingDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.SelfBookingMode is not (UnitPolicyDefaults.Confirmed or UnitPolicyDefaults.AwaitingConfirmation))
        {
            errors["selfBookingMode"] = [$"Must be '{UnitPolicyDefaults.Confirmed}' or '{UnitPolicyDefaults.AwaitingConfirmation}'."];
        }

        if (request.MinNoticeHours is not (>= 0 and <= UnitPolicyDefaults.MaxNoticeHours))
        {
            errors["minNoticeHours"] = [$"Must be between 0 and {UnitPolicyDefaults.MaxNoticeHours}."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (await access.ResolveAdministeredUnitAsync(unitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        var policy = await db.UnitPolicies.FirstOrDefaultAsync(row => row.UnitId == unitId, cancellationToken);
        if (policy is null)
        {
            policy = new UnitPolicy { TenantId = unit.TenantId, UnitId = unitId };
            db.UnitPolicies.Add(policy);
        }

        (policy.SelfBookingMode, policy.MinNoticeHours, policy.UpdatedAt, policy.UpdatedBy) =
            (request.SelfBookingMode!, request.MinNoticeHours!.Value, clock.GetUtcNow(), unit.UserId);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToResponse(policy));
    }

    private static UnitPolicyResponse ToResponse(UnitPolicy policy) => new(policy.UnitId, policy.SelfBookingMode, policy.MinNoticeHours);
}
