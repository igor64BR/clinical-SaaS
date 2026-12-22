using Clinical.Identity.Contracts;
using Clinical.Scheduling.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinical.Scheduling.Hours;

public static class HoursEndpoints
{
    public static IEndpointRouteBuilder MapSchedulingHoursEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/scheduling").WithTags("Scheduling");

        group.MapGet("/working-hours", GetHoursAsync)
            .RequirePermission(Permissions.SchedulingRead)
            .Produces<WorkingHoursResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/working-hours", PutHoursAsync)
            .RequirePermission(Permissions.SchedulingWrite)
            .Produces<WorkingHoursResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/exceptions", ListExceptionsAsync)
            .RequirePermission(Permissions.SchedulingRead)
            .Produces<IReadOnlyList<ExceptionResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/exceptions", CreateExceptionAsync)
            .RequirePermission(Permissions.SchedulingWrite)
            .Produces<ExceptionResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/exceptions/{id:guid}", DeleteExceptionAsync)
            .RequirePermission(Permissions.SchedulingWrite)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    private static async Task<IResult> GetHoursAsync(
        Guid unitId,
        Guid clinicianId,
        SchedulingAccess access,
        SchedulingDbContext db,
        CancellationToken cancellationToken)
    {
        if (await access.ResolveUnitAsync(unitId, cancellationToken) is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(await LoadHoursAsync(db, unitId, clinicianId, cancellationToken));
    }

    private static async Task<IResult> PutHoursAsync(
        WorkingHoursRequest request,
        SchedulingAccess access,
        SchedulingDbContext db,
        IMembershipDirectory memberships,
        CancellationToken cancellationToken)
    {
        if (HoursValidator.Validate(request) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var (unitId, clinicianId) = (request.UnitId!.Value, request.ClinicianId!.Value);
        if (await access.ResolveUnitAsync(unitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        if (!await access.CanEditHoursOfAsync(unit, clinicianId, cancellationToken))
        {
            return SchedulingResults.Forbidden();
        }

        if (!await memberships.HasRoleAsync(unit.TenantId, unitId, clinicianId, TeamRole.Clinician, cancellationToken))
        {
            return SchedulingResults.Invalid("clinicianId", "User is not a clinician of this unit.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.WorkingHours.Where(hour => hour.UnitId == unitId && hour.ClinicianUserId == clinicianId).ExecuteDeleteAsync(cancellationToken);
        db.WorkingHours.AddRange(request.Ranges!.Select(range => new WorkingHour
        {
            Id = Guid.NewGuid(),
            TenantId = unit.TenantId,
            UnitId = unitId,
            ClinicianUserId = clinicianId,
            Weekday = range.DayOfWeek,
            StartTime = TimeOnly.ParseExact(range.Start, "HH:mm", System.Globalization.CultureInfo.InvariantCulture),
            EndTime = TimeOnly.ParseExact(range.End, "HH:mm", System.Globalization.CultureInfo.InvariantCulture),
        }));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return SchedulingResults.Conflict("concurrent_change", "Working hours were changed by someone else. Reload and try again.");
        }

        return Results.Ok(await LoadHoursAsync(db, unitId, clinicianId, cancellationToken));
    }

    private static async Task<IResult> ListExceptionsAsync(
        Guid unitId,
        Guid? clinicianId,
        DateOnly from,
        DateOnly to,
        SchedulingAccess access,
        SchedulingDbContext db,
        CancellationToken cancellationToken)
    {
        if (to < from || to.DayNumber - from.DayNumber > HoursValidator.MaxExceptionWindowDays || !SchedulingResults.IsSaneYear(from.Year) || !SchedulingResults.IsSaneYear(to.Year))
        {
            return SchedulingResults.Invalid("to", $"Window must be ordered and at most {HoursValidator.MaxExceptionWindowDays} days.");
        }

        if (await access.ResolveUnitAsync(unitId, cancellationToken) is null)
        {
            return Results.NotFound();
        }

        var query = db.ScheduleBlocks.AsNoTracking().Where(e => e.UnitId == unitId && e.Date >= from && e.Date <= to);
        if (clinicianId is { } clinician)
        {
            query = query.Where(e => e.ClinicianUserId == null || e.ClinicianUserId == clinician);
        }

        var rows = await query.OrderBy(e => e.Date).ThenBy(e => e.StartTime).ThenBy(e => e.Id).ToListAsync(cancellationToken);
        return Results.Ok(rows.Select(ToResponse).ToList());
    }

    private static async Task<IResult> CreateExceptionAsync(
        ExceptionRequest request,
        SchedulingAccess access,
        SchedulingDbContext db,
        IMembershipDirectory memberships,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (HoursValidator.Validate(request) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var unitId = request.UnitId!.Value;
        if (await access.ResolveUnitAsync(unitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        if (!await access.CanEditHoursOfAsync(unit, request.ClinicianId, cancellationToken))
        {
            return SchedulingResults.Forbidden();
        }

        if (request.ClinicianId is { } clinicianId
            && !await memberships.HasRoleAsync(unit.TenantId, unitId, clinicianId, TeamRole.Clinician, cancellationToken))
        {
            return SchedulingResults.Invalid("clinicianId", "User is not a clinician of this unit.");
        }

        var exception = new ScheduleBlock
        {
            Id = Guid.NewGuid(),
            TenantId = unit.TenantId,
            UnitId = unitId,
            ClinicianUserId = request.ClinicianId,
            Date = request.Date!.Value,
            StartTime = request.Start is null ? null : TimeOnly.ParseExact(request.Start, "HH:mm", System.Globalization.CultureInfo.InvariantCulture),
            EndTime = request.End is null ? null : TimeOnly.ParseExact(request.End, "HH:mm", System.Globalization.CultureInfo.InvariantCulture),
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = unit.UserId,
        };
        db.ScheduleBlocks.Add(exception);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/scheduling/exceptions/{exception.Id}", ToResponse(exception));
    }

    private static async Task<IResult> DeleteExceptionAsync(
        Guid id,
        SchedulingAccess access,
        SchedulingDbContext db,
        CancellationToken cancellationToken)
    {
        var exception = await db.ScheduleBlocks.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exception is null || await access.ResolveUnitAsync(exception.UnitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        if (!await access.CanEditHoursOfAsync(unit, exception.ClinicianUserId, cancellationToken))
        {
            return SchedulingResults.Forbidden();
        }

        db.ScheduleBlocks.Remove(exception);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<WorkingHoursResponse> LoadHoursAsync(SchedulingDbContext db, Guid unitId, Guid clinicianId, CancellationToken cancellationToken)
    {
        var rows = await db.WorkingHours.AsNoTracking()
            .Where(hour => hour.UnitId == unitId && hour.ClinicianUserId == clinicianId)
            .OrderBy(hour => hour.Weekday).ThenBy(hour => hour.StartTime)
            .ToListAsync(cancellationToken);
        return new WorkingHoursResponse(
            unitId,
            clinicianId,
            rows.Select(hour => new WorkingRange(hour.Weekday, SchedulingResults.FormatTime(hour.StartTime), SchedulingResults.FormatTime(hour.EndTime))).ToList());
    }

    private static ExceptionResponse ToResponse(ScheduleBlock e) =>
        new(
            e.Id,
            e.UnitId,
            e.ClinicianUserId,
            e.Date,
            e.StartTime is { } start ? SchedulingResults.FormatTime(start) : null,
            e.EndTime is { } end ? SchedulingResults.FormatTime(end) : null,
            e.Reason);
}
