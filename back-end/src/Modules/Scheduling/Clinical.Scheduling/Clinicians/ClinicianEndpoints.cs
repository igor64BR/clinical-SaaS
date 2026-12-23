using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Clinical.Scheduling.Clinicians;

/// <summary>Clinician of the unit for agenda filters: id and name only, never clinical data.</summary>
public sealed record ClinicianResponse(Guid Id, string Name);

public static class ClinicianEndpoints
{
    public static IEndpointRouteBuilder MapSchedulingClinicianEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGroup("/api/scheduling").WithTags("Scheduling")
            .MapGet("/clinicians", ListAsync)
            .RequirePermission(Permissions.SchedulingRead)
            .Produces<IReadOnlyList<ClinicianResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return routes;
    }

    private static async Task<IResult> ListAsync(
        Guid unitId,
        SchedulingAccess access,
        IMembershipDirectory memberships,
        CancellationToken cancellationToken)
    {
        if (await access.ResolveUnitAsync(unitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        var members = await memberships.ListByRoleAsync(unit.TenantId, unit.UnitId, TeamRole.Clinician, cancellationToken);
        return Results.Ok(members.Select(m => new ClinicianResponse(m.UserId, m.FullName)).ToList());
    }
}
