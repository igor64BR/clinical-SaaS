using Clinical.Catalog.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Scheduling.Calendar;
using Clinical.Scheduling.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Scheduling.Availability;

public sealed record SlotResponse(DateTimeOffset StartsAt, DateTimeOffset EndsAt);

public sealed record AvailabilityResponse(Guid UnitId, Guid ClinicianId, Guid ServiceId, int DurationMinutes, string TimeZone, IReadOnlyList<SlotResponse> Slots);

public static class AvailabilityEndpoints
{
    public const int MaxWindowDays = 31;

    public static IEndpointRouteBuilder MapSchedulingAvailabilityEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGroup("/api/scheduling").WithTags("Scheduling")
            .MapGet("/availability", GetAsync)
            .RequirePermission(Permissions.SchedulingRead)
            .Produces<AvailabilityResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return routes;
    }

    internal static bool IsValidWindow(DateOnly from, DateOnly to) =>
        to >= from && to.DayNumber - from.DayNumber < MaxWindowDays && SchedulingResults.IsSaneYear(from.Year) && SchedulingResults.IsSaneYear(to.Year);

    /// <summary>Free start times of one clinician for one service between two local dates of the unit (inclusive).</summary>
    private static async Task<IResult> GetAsync(
        Guid unitId,
        Guid clinicianId,
        Guid serviceId,
        DateOnly from,
        DateOnly to,
        SchedulingAccess access,
        SchedulingDbContext db,
        ICatalogDirectory catalog,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (!IsValidWindow(from, to))
        {
            return SchedulingResults.Invalid("to", $"Window must be ordered and span at most {MaxWindowDays} days.");
        }

        if (await access.ResolveUnitAsync(unitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        return await ComputeAsync(unit, clinicianId, serviceId, from, to, db, catalog, clock, cancellationToken);
    }

    /// <summary>Shared by the staff route and the patient route; the caller has already resolved and authorized the unit.</summary>
    internal static async Task<IResult> ComputeAsync(
        ActiveUnit unit,
        Guid clinicianId,
        Guid serviceId,
        DateOnly from,
        DateOnly to,
        SchedulingDbContext db,
        ICatalogDirectory catalog,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var unitId = unit.UnitId;
        var service = await catalog.FindActiveServiceAsync(unit.TenantId, serviceId, cancellationToken);
        if (service is null)
        {
            return Results.NotFound();
        }

        if (!await catalog.IsClinicianEnabledAsync(unit.TenantId, serviceId, unitId, clinicianId, cancellationToken))
        {
            return SchedulingResults.Conflict("clinician_not_enabled", "Clinician is not enabled for this service in this unit.");
        }

        var calculator = new ScheduleCalculator(unit.Zone);
        var (hours, exceptions) = await ScheduleRules.LoadAsync(db, unitId, clinicianId, from, to, cancellationToken);
        var windowStart = calculator.ToUtc(from, TimeOnly.MinValue);
        var windowEnd = calculator.ToUtc(to.AddDays(1), TimeOnly.MinValue);
        var blocking = AppointmentStateMachine.Blocking;
        var busy = await db.Appointments.AsNoTracking()
            .Where(a => a.ClinicianUserId == clinicianId && blocking.Contains(a.Status) && a.StartsAt < windowEnd && a.EndsAt > windowStart)
            .Select(a => new Interval(a.StartsAt, a.EndsAt))
            .ToListAsync(cancellationToken);

        var slots = calculator.Slots(from, to, hours, exceptions, busy, service.DurationMinutes, clock.GetUtcNow());
        return Results.Ok(new AvailabilityResponse(
            unitId,
            clinicianId,
            serviceId,
            service.DurationMinutes,
            unit.Zone.Id,
            slots.Select(slot => new SlotResponse(slot.Start, slot.End)).ToList()));
    }
}
