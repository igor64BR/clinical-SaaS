using System.Data.Common;
using Clinical.Catalog.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Patients.Contracts;
using Clinical.Scheduling.Calendar;
using Clinical.Scheduling.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Clinical.Scheduling.Appointments;

public static class AppointmentEndpoints
{
    private const int MaxListed = 2000;

    public static IEndpointRouteBuilder MapSchedulingAppointmentEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/scheduling/appointments").WithTags("Scheduling");

        group.MapGet("/", ListAsync)
            .RequirePermission(Permissions.SchedulingRead)
            .Produces<IReadOnlyList<AppointmentResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}", GetAsync)
            .RequirePermission(Permissions.SchedulingRead)
            .Produces<AppointmentResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .RequirePermission(Permissions.SchedulingWrite)
            .Produces<AppointmentResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/reschedule", RescheduleAsync)
            .RequirePermission(Permissions.SchedulingWrite)
            .Produces<AppointmentResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:guid}/cancel", CancelAsync)
            .RequirePermission(Permissions.SchedulingWrite)
            .Produces<AppointmentResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        MapTransition(group, "/{id:guid}/confirm", AppointmentAction.Confirm);
        MapTransition(group, "/{id:guid}/complete", AppointmentAction.Complete);
        MapTransition(group, "/{id:guid}/no-show", AppointmentAction.MarkNoShow);
        return routes;
    }

    private static void MapTransition(RouteGroupBuilder group, string pattern, AppointmentAction action) =>
        group.MapPost(
                pattern,
                (Guid id, SchedulingAccess access, SchedulingDbContext db, IPatientDirectory patients, AppointmentNotifications notifications, TimeProvider clock, CancellationToken ct) =>
                    TransitionAsync(id, action, null, access, db, patients, notifications, clock, ct))
            .RequirePermission(Permissions.SchedulingWrite)
            .Produces<AppointmentResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> ListAsync(
        Guid unitId,
        Guid? clinicianId,
        DateTimeOffset from,
        DateTimeOffset to,
        bool? includeCancelled,
        SchedulingAccess access,
        SchedulingDbContext db,
        IPatientDirectory patients,
        CancellationToken cancellationToken)
    {
        if (!SchedulingResults.IsSaneYear(from.Year) || !SchedulingResults.IsSaneYear(to.Year) || to <= from || to - from > TimeSpan.FromDays(AppointmentRequestValidator.MaxWindowDays))
        {
            return SchedulingResults.Invalid("to", $"Window must be ordered and at most {AppointmentRequestValidator.MaxWindowDays} days.");
        }

        if (await access.ResolveUnitAsync(unitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        var windowStart = from.ToUniversalTime();
        var windowEnd = to.ToUniversalTime();
        var query = db.Appointments.AsNoTracking().Where(a => a.UnitId == unitId && a.StartsAt < windowEnd && a.EndsAt > windowStart);
        if (clinicianId is { } clinician)
        {
            query = query.Where(a => a.ClinicianUserId == clinician);
        }

        if (includeCancelled != true)
        {
            var hidden = new[] { AppointmentStatus.CancelledByPatient, AppointmentStatus.CancelledByClinic, AppointmentStatus.Expired };
            query = query.Where(a => !hidden.Contains(a.Status));
        }

        var rows = await query.OrderBy(a => a.StartsAt).ThenBy(a => a.Id).Take(MaxListed).ToListAsync(cancellationToken);
        return Results.Ok(await ToResponsesAsync(unit.TenantId, rows, patients, cancellationToken));
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        SchedulingAccess access,
        SchedulingDbContext db,
        IPatientDirectory patients,
        CancellationToken cancellationToken)
    {
        var appointment = await db.Appointments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (appointment is null || await access.ResolveUnitAsync(appointment.UnitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        return Results.Ok((await ToResponsesAsync(unit.TenantId, [appointment], patients, cancellationToken))[0]);
    }

    private static async Task<IResult> CreateAsync(
        CreateAppointmentRequest request,
        SchedulingAccess access,
        SchedulingDbContext db,
        ICatalogDirectory catalog,
        IMembershipDirectory memberships,
        IPatientDirectory patients,
        AppointmentNotifications notifications,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (AppointmentRequestValidator.Validate(request, now) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var (unitId, clinicianId, patientId, serviceId) = (request.UnitId!.Value, request.ClinicianId!.Value, request.PatientId!.Value, request.ServiceId!.Value);
        if (await access.ResolveUnitAsync(unitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        if (!await access.CanWriteAgendaOfAsync(unit, clinicianId, cancellationToken))
        {
            return SchedulingResults.Forbidden();
        }

        var service = await catalog.FindActiveServiceAsync(unit.TenantId, serviceId, cancellationToken);
        if (service is null)
        {
            return SchedulingResults.Invalid("serviceId", "Service not found or inactive.");
        }

        var contacts = await patients.FindAsync(unit.TenantId, [patientId], cancellationToken);
        if (contacts.Count == 0)
        {
            return SchedulingResults.Invalid("patientId", "Patient not found.");
        }

        var start = request.StartsAt!.Value.ToUniversalTime();
        var interval = new Interval(start, start.AddMinutes(service.DurationMinutes));
        if (await CheckBookableAsync(unit, clinicianId, serviceId, interval, checkEnablement: true, db, catalog, memberships, cancellationToken) is { } rejected)
        {
            return rejected;
        }

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            TenantId = unit.TenantId,
            UnitId = unitId,
            ClinicianUserId = clinicianId,
            PatientId = patientId,
            ServiceId = serviceId,
            ServiceName = service.Name,
            StartsAt = interval.Start,
            EndsAt = interval.End,
            Status = request.Confirmed == true ? AppointmentStatus.Confirmed : AppointmentStatus.AwaitingConfirmation,
            CreatedAt = now,
            CreatedBy = unit.UserId,
        };
        db.Appointments.Add(appointment);
        if (await TrySaveAsync(db, (transaction, token) => notifications.OnCreatedAsync(transaction, appointment, unit.Zone, token), cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return Results.Created($"/api/scheduling/appointments/{appointment.Id}", (await ToResponsesAsync(unit.TenantId, [appointment], patients, cancellationToken))[0]);
    }

    private static async Task<IResult> RescheduleAsync(
        Guid id,
        RescheduleRequest request,
        SchedulingAccess access,
        SchedulingDbContext db,
        ICatalogDirectory catalog,
        IMembershipDirectory memberships,
        IPatientDirectory patients,
        AppointmentNotifications notifications,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (AppointmentRequestValidator.Validate(request, now) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (appointment is null || await access.ResolveUnitAsync(appointment.UnitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        var clinicianId = request.ClinicianId ?? appointment.ClinicianUserId;
        if (!await access.CanWriteAgendaOfAsync(unit, appointment.ClinicianUserId, cancellationToken)
            || !await access.CanWriteAgendaOfAsync(unit, clinicianId, cancellationToken))
        {
            return SchedulingResults.Forbidden();
        }

        if (!AppointmentStateMachine.TryApply(appointment.Status, AppointmentAction.Reschedule, out var next))
        {
            return InvalidTransition(appointment.Status);
        }

        var start = request.StartsAt!.Value.ToUniversalTime();
        var interval = new Interval(start, start + (appointment.EndsAt - appointment.StartsAt));
        var changedClinician = clinicianId != appointment.ClinicianUserId;
        if (await CheckBookableAsync(unit, clinicianId, appointment.ServiceId, interval, changedClinician, db, catalog, memberships, cancellationToken) is { } rejected)
        {
            return rejected;
        }

        var previousStart = appointment.StartsAt;
        (appointment.ClinicianUserId, appointment.StartsAt, appointment.EndsAt, appointment.Status) = (clinicianId, interval.Start, interval.End, next);
        Touch(appointment, unit, now);
        if (await TrySaveAsync(db, (transaction, token) => notifications.OnRescheduledAsync(transaction, appointment, previousStart, unit.Zone, token), cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return Results.Ok((await ToResponsesAsync(unit.TenantId, [appointment], patients, cancellationToken))[0]);
    }

    private static async Task<IResult> CancelAsync(
        Guid id,
        CancelRequest request,
        SchedulingAccess access,
        SchedulingDbContext db,
        IPatientDirectory patients,
        AppointmentNotifications notifications,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (AppointmentRequestValidator.Validate(request) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var action = request.CancelledBy == AppointmentRequestValidator.ByPatient ? AppointmentAction.CancelByPatient : AppointmentAction.CancelByClinic;
        return await TransitionAsync(id, action, request.Reason!.Trim(), access, db, patients, notifications, clock, cancellationToken);
    }

    private static async Task<IResult> TransitionAsync(
        Guid id,
        AppointmentAction action,
        string? cancelReason,
        SchedulingAccess access,
        SchedulingDbContext db,
        IPatientDirectory patients,
        AppointmentNotifications notifications,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (appointment is null || await access.ResolveUnitAsync(appointment.UnitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        if (!await access.CanWriteAgendaOfAsync(unit, appointment.ClinicianUserId, cancellationToken))
        {
            return SchedulingResults.Forbidden();
        }

        var now = clock.GetUtcNow();
        if (!AppointmentStateMachine.TryApply(appointment.Status, action, out var next))
        {
            return InvalidTransition(appointment.Status);
        }

        if (action is AppointmentAction.Complete or AppointmentAction.MarkNoShow && now < appointment.StartsAt)
        {
            return SchedulingResults.Conflict("too_early", "The appointment has not started yet.");
        }

        appointment.Status = next;
        appointment.CancelReason = cancelReason ?? appointment.CancelReason;
        Touch(appointment, unit, now);
        Func<DbTransaction, CancellationToken, Task>? inTransaction = action is AppointmentAction.CancelByPatient or AppointmentAction.CancelByClinic
            ? (transaction, token) => notifications.OnCancelledAsync(transaction, appointment, unit.Zone, token)
            : null;
        if (await TrySaveAsync(db, inTransaction, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return Results.Ok((await ToResponsesAsync(unit.TenantId, [appointment], patients, cancellationToken))[0]);
    }

    /// <summary>Clinician enabled for the service, clinician role in the unit, and the whole interval inside working time.</summary>
    internal static async Task<IResult?> CheckBookableAsync(
        ActiveUnit unit,
        Guid clinicianId,
        Guid serviceId,
        Interval interval,
        bool checkEnablement,
        SchedulingDbContext db,
        ICatalogDirectory catalog,
        IMembershipDirectory memberships,
        CancellationToken cancellationToken)
    {
        if (checkEnablement
            && (!await memberships.HasRoleAsync(unit.TenantId, unit.UnitId, clinicianId, TeamRole.Clinician, cancellationToken)
                || !await catalog.IsClinicianEnabledAsync(unit.TenantId, serviceId, unit.UnitId, clinicianId, cancellationToken)))
        {
            return SchedulingResults.Conflict("clinician_not_enabled", "Clinician is not an enabled clinician for this service in this unit.");
        }

        var calculator = new ScheduleCalculator(unit.Zone);
        var (from, to) = calculator.LocalDatesOf(interval.Start, interval.End);
        var (hours, exceptions) = await ScheduleRules.LoadAsync(db, unit.UnitId, clinicianId, from, to, cancellationToken);
        return calculator.IsWithinWorkingTime(interval, hours, exceptions)
            ? null
            : SchedulingResults.Conflict("outside_working_time", "The time is outside the working hours or on a day off.");
    }

    internal static void Touch(Appointment appointment, ActiveUnit unit, DateTimeOffset now) =>
        (appointment.UpdatedAt, appointment.UpdatedBy) = (now, unit.UserId);

    internal static IResult InvalidTransition(AppointmentStatus current) =>
        SchedulingResults.Conflict("invalid_transition", $"The action is not allowed while the appointment is {current}.");

    /// <summary>The exclusion constraint is the only real overlap guard: it holds under concurrency, so its violation is a 409.</summary>
    /// <remarks>
    /// Concurrent inserts checked by the GiST exclusion constraint can deadlock (40P01); the victim is rolled back,
    /// so the save is retried and then ends either committed or as an exclusion violation (409), never a 500.
    /// </remarks>
    internal static async Task<IResult?> TrySaveAsync(SchedulingDbContext db, Func<DbTransaction, CancellationToken, Task>? inTransaction, CancellationToken cancellationToken)
    {
        const int maxAttempts = 5;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await SaveOnceAsync(db, inTransaction, cancellationToken);
            }
            catch (Exception ex) when (attempt < maxAttempts && IsDeadlock(ex))
            {
                await Task.Delay(Random.Shared.Next(10, 50) * attempt, cancellationToken);
            }
        }
    }

    private static bool IsDeadlock(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is PostgresException { SqlState: PostgresErrorCodes.DeadlockDetected })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Saves inside a transaction that first takes a per-clinician advisory lock, so concurrent writes for the same
    /// clinician queue up instead of waiting on each other inside the exclusion check (the source of 40P01).
    /// </summary>
    private static async Task<IResult?> SaveOnceAsync(SchedulingDbContext db, Func<DbTransaction, CancellationToken, Task>? inTransaction, CancellationToken cancellationToken)
    {
        try
        {
            var keys = db.ChangeTracker.Entries<Appointment>()
                .Where(e => e.State is EntityState.Added or EntityState.Modified)
                .Select(e => $"scheduling.appointments:{e.Entity.TenantId}:{e.Entity.ClinicianUserId}")
                .Distinct()
                .Order(StringComparer.Ordinal)
                .ToList();

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            foreach (var key in keys)
            {
                await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", cancellationToken);
            }

            await db.SaveChangesAsync(cancellationToken);
            if (inTransaction is not null)
            {
                // Outbox rows join the same transaction: a rollback drops them with the change.
                await inTransaction(transaction.GetDbTransaction(), cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            return SchedulingResults.Conflict("slot_taken", "The clinician already has an appointment at this time.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return SchedulingResults.Conflict("concurrent_change", "The appointment was changed by someone else. Reload and try again.");
        }
    }

    private static async Task<IReadOnlyList<AppointmentResponse>> ToResponsesAsync(
        Guid tenantId,
        IReadOnlyList<Appointment> appointments,
        IPatientDirectory patients,
        CancellationToken cancellationToken)
    {
        var contacts = (await patients.FindAsync(tenantId, appointments.Select(a => a.PatientId).Distinct().ToList(), cancellationToken))
            .ToDictionary(contact => contact.Id);
        return appointments.Select(a =>
        {
            var patient = contacts.TryGetValue(a.PatientId, out var contact)
                ? new PatientBrief(contact.Id, contact.FullName, contact.SocialName, contact.Mobile)
                : new PatientBrief(a.PatientId, null, null, null);
            return new AppointmentResponse(a.Id, a.UnitId, a.ClinicianUserId, a.ServiceId, a.ServiceName, a.StartsAt, a.EndsAt, a.Status.ToString(), a.CancelReason, patient);
        }).ToList();
    }
}
