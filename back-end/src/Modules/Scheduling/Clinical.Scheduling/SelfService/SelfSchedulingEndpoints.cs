using Clinical.Catalog.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Organizations.Contracts;
using Clinical.Scheduling.Appointments;
using Clinical.Scheduling.Availability;
using Clinical.Scheduling.Calendar;
using Clinical.Scheduling.Persistence;
using Clinical.Scheduling.Policy;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Scheduling.SelfService;

public sealed record SelfBookRequest(Guid? UnitId, Guid? ClinicianId, Guid? ServiceId, DateTimeOffset? StartsAt);

public sealed record SelfRescheduleRequest(DateTimeOffset? StartsAt);

public sealed record SelfCancelRequest(string? Reason);

/// <summary>Clinician a patient may pick (id and name only).</summary>
public sealed record SelfClinicianOption(Guid Id, string Name);

/// <summary>Service a patient may book in a unit, with its clinicians.</summary>
public sealed record SelfServiceOption(Guid Id, string Name, int DurationMinutes, IReadOnlyList<SelfClinicianOption> Clinicians);

/// <summary>Active unit of the tenant with what can be booked there.</summary>
public sealed record SelfUnitOption(Guid Id, string Name, string TimeZone, IReadOnlyList<SelfServiceOption> Services);

/// <summary>What the patient sees of an own appointment. No other patient, no clinical data.</summary>
/// <param name="UnitName">Name of the unit of the appointment.</param>
/// <param name="UnitPhone">Phone (or WhatsApp) of the unit, null when the unit has none.</param>
/// <param name="ChangeableUntil">Last moment the patient may cancel or reschedule (start minus the notice of the unit).</param>
public sealed record SelfAppointmentResponse(
    Guid Id,
    Guid UnitId,
    Guid ClinicianId,
    Guid ServiceId,
    string ServiceName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    DateTimeOffset ChangeableUntil,
    string? ClinicianName = null,
    string? UnitName = null,
    string? UnitPhone = null);

/// <summary>Patient self scheduling (RF-AGE-08/09/13). The patient is the record linked to the account in the token tenant.</summary>
public static class SelfSchedulingEndpoints
{
    public const string NoticeCode = "self-service-notice";

    private const int MaxListed = 200;

    public static IEndpointRouteBuilder MapSchedulingSelfEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/scheduling/me").WithTags("Scheduling");

        group.MapGet("/options", OptionsAsync)
            .RequirePermission(Permissions.SchedulingSelf)
            .Produces<IReadOnlyList<SelfUnitOption>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/availability", AvailabilityAsync)
            .RequirePermission(Permissions.SchedulingSelf)
            .Produces<AvailabilityResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/appointments", ListAsync)
            .RequirePermission(Permissions.SchedulingSelf)
            .Produces<IReadOnlyList<SelfAppointmentResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/appointments", BookAsync)
            .RequirePermission(Permissions.SchedulingSelf)
            .Produces<SelfAppointmentResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/appointments/{id:guid}/cancel", CancelAsync)
            .RequirePermission(Permissions.SchedulingSelf)
            .Produces<SelfAppointmentResponse>()
            .ValidatedChange();

        group.MapPost("/appointments/{id:guid}/reschedule", RescheduleAsync)
            .RequirePermission(Permissions.SchedulingSelf)
            .Produces<SelfAppointmentResponse>()
            .ValidatedChange();
        return routes;
    }

    private static RouteHandlerBuilder ValidatedChange(this RouteHandlerBuilder builder) =>
        builder
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    private static async Task<IResult> AvailabilityAsync(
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
        if (!AvailabilityEndpoints.IsValidWindow(from, to))
        {
            return SchedulingResults.Invalid("to", $"Window must be ordered and span at most {AvailabilityEndpoints.MaxWindowDays} days.");
        }

        if (await access.ResolveOwnPatientAsync(cancellationToken) is null
            || await access.ResolveUnitOfTenantAsync(unitId, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        return await AvailabilityEndpoints.ComputeAsync(unit, clinicianId, serviceId, from, to, db, catalog, clock, cancellationToken);
    }

    /// <summary>Units, services and clinicians the patient can book. A patient role holds no catalog or unit permission, so this route is the only way to discover them.</summary>
    private static async Task<IResult> OptionsAsync(
        SchedulingAccess access,
        ICurrentUser currentUser,
        IUnitDirectory units,
        ICatalogDirectory catalog,
        IMembershipDirectory memberships,
        CancellationToken cancellationToken)
    {
        if (await access.ResolveOwnPatientAsync(cancellationToken) is null || currentUser.TenantId is not { } tenantId)
        {
            return Results.NotFound();
        }

        var result = new List<SelfUnitOption>();
        foreach (var unit in await units.ListActiveUnitsAsync(tenantId, cancellationToken))
        {
            var bookable = await catalog.ListBookableAsync(tenantId, unit.Id, cancellationToken);
            var names = await memberships.FindNamesAsync(tenantId, bookable.SelectMany(b => b.ClinicianIds).Distinct().ToList(), cancellationToken);
            var services = bookable
                .Select(b => new SelfServiceOption(
                    b.Service.Id,
                    b.Service.Name,
                    b.Service.DurationMinutes,
                    b.ClinicianIds.Where(names.ContainsKey).Select(id => new SelfClinicianOption(id, names[id])).OrderBy(c => c.Name).ToList()))
                .Where(service => service.Clinicians.Count > 0)
                .ToList();
            if (services.Count > 0)
            {
                result.Add(new SelfUnitOption(unit.Id, unit.Name, unit.TimeZone, services));
            }
        }

        return Results.Ok(result);
    }

    private static async Task<IResult> ListAsync(SchedulingAccess access, SchedulingDbContext db, IMembershipDirectory memberships, IUnitDirectory units, ICurrentUser currentUser, CancellationToken cancellationToken)
    {
        if (await access.ResolveOwnPatientAsync(cancellationToken) is not { } patientId)
        {
            return Results.NotFound();
        }

        var rows = await db.Appointments.AsNoTracking()
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.StartsAt)
            .Take(MaxListed)
            .ToListAsync(cancellationToken);
        var unitIds = rows.Select(a => a.UnitId).Distinct().ToList();
        var policies = (await db.UnitPolicies.AsNoTracking().Where(p => unitIds.Contains(p.UnitId)).ToListAsync(cancellationToken))
            .ToDictionary(p => p.UnitId);
        var names = currentUser.TenantId is { } tenantId
            ? await memberships.FindNamesAsync(tenantId, rows.Select(a => a.ClinicianUserId).Distinct().ToList(), cancellationToken)
            : new Dictionary<Guid, string>();
        var unitInfo = currentUser.TenantId is { } tenant
            ? (await units.FindUnitsAsync(tenant, unitIds, cancellationToken)).ToDictionary(u => u.Id)
            : [];
        return Results.Ok(rows
            .Select(a => ToResponse(a, policies.TryGetValue(a.UnitId, out var policy) ? policy.MinNoticeHours : UnitPolicyDefaults.MinNoticeHours) with
            {
                ClinicianName = names.GetValueOrDefault(a.ClinicianUserId),
                UnitName = unitInfo.GetValueOrDefault(a.UnitId)?.Name,
                UnitPhone = unitInfo.GetValueOrDefault(a.UnitId)?.Phone,
            })
            .ToList());
    }

    private static async Task<IResult> BookAsync(
        SelfBookRequest request,
        SchedulingAccess access,
        SchedulingDbContext db,
        ICatalogDirectory catalog,
        IMembershipDirectory memberships,
        IUnitDirectory units,
        AppointmentNotifications notifications,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var shape = new CreateAppointmentRequest(request.UnitId, request.ClinicianId, Guid.NewGuid(), request.ServiceId, request.StartsAt, null);
        if (AppointmentRequestValidator.Validate(shape, now) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        if (await access.ResolveOwnPatientAsync(cancellationToken) is not { } patientId
            || await access.ResolveUnitOfTenantAsync(request.UnitId!.Value, cancellationToken) is not { } unit)
        {
            return Results.NotFound();
        }

        var service = await catalog.FindActiveServiceAsync(unit.TenantId, request.ServiceId!.Value, cancellationToken);
        if (service is null)
        {
            return SchedulingResults.Invalid("serviceId", "Service not found or inactive.");
        }

        var clinicianId = request.ClinicianId!.Value;
        var start = request.StartsAt!.Value.ToUniversalTime();
        var interval = new Interval(start, start.AddMinutes(service.DurationMinutes));
        var policy = await UnitPolicyEndpoints.LoadAsync(db, unit.UnitId, cancellationToken);
        if (TooSoon(start, policy, now))
        {
            return await NoticeRejectedAsync(policy, unit, units, cancellationToken);
        }

        if (await AppointmentEndpoints.CheckBookableAsync(unit, clinicianId, service.Id, interval, checkEnablement: true, db, catalog, memberships, cancellationToken) is { } rejected)
        {
            return rejected;
        }

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            TenantId = unit.TenantId,
            UnitId = unit.UnitId,
            ClinicianUserId = clinicianId,
            PatientId = patientId,
            ServiceId = service.Id,
            ServiceName = service.Name,
            StartsAt = interval.Start,
            EndsAt = interval.End,
            Status = policy.SelfBookingMode == UnitPolicyDefaults.Confirmed ? AppointmentStatus.Confirmed : AppointmentStatus.AwaitingConfirmation,
            CreatedAt = now,
            CreatedBy = unit.UserId,
        };
        db.Appointments.Add(appointment);
        if (await AppointmentEndpoints.TrySaveAsync(db, (transaction, token) => notifications.OnCreatedAsync(transaction, appointment, unit.Zone, token), cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return Results.Created($"/api/scheduling/me/appointments/{appointment.Id}", await ToDetailedAsync(appointment, policy, unit, units, cancellationToken));
    }

    private static async Task<IResult> CancelAsync(
        Guid id,
        SelfCancelRequest? request,
        SchedulingAccess access,
        SchedulingDbContext db,
        IUnitDirectory units,
        AppointmentNotifications notifications,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var reason = request?.Reason?.Trim();
        if (reason is { Length: > AppointmentRequestValidator.MaxReasonLength })
        {
            return SchedulingResults.Invalid("reason", $"Reason must have at most {AppointmentRequestValidator.MaxReasonLength} characters.");
        }

        if (await FindOwnAsync(id, access, db, cancellationToken) is not var (appointment, unit))
        {
            return Results.NotFound();
        }

        if (!AppointmentStateMachine.TryApply(appointment.Status, AppointmentAction.CancelByPatient, out var next))
        {
            return AppointmentEndpoints.InvalidTransition(appointment.Status);
        }

        var policy = await UnitPolicyEndpoints.LoadAsync(db, unit.UnitId, cancellationToken);
        var now = clock.GetUtcNow();
        if (TooSoon(appointment.StartsAt, policy, now))
        {
            return await NoticeRejectedAsync(policy, unit, units, cancellationToken);
        }

        appointment.Status = next;
        appointment.CancelReason = string.IsNullOrEmpty(reason) ? appointment.CancelReason : reason;
        AppointmentEndpoints.Touch(appointment, unit, now);
        if (await AppointmentEndpoints.TrySaveAsync(db, (transaction, token) => notifications.OnCancelledAsync(transaction, appointment, unit.Zone, token), cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return Results.Ok(await ToDetailedAsync(appointment, policy, unit, units, cancellationToken));
    }

    /// <summary>Same appointment id, so a charge linked to it follows the new time (RN-38).</summary>
    private static async Task<IResult> RescheduleAsync(
        Guid id,
        SelfRescheduleRequest request,
        SchedulingAccess access,
        SchedulingDbContext db,
        ICatalogDirectory catalog,
        IMembershipDirectory memberships,
        IUnitDirectory units,
        AppointmentNotifications notifications,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (AppointmentRequestValidator.Validate(new RescheduleRequest(request.StartsAt, null), now) is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        if (await FindOwnAsync(id, access, db, cancellationToken) is not var (appointment, unit))
        {
            return Results.NotFound();
        }

        if (!AppointmentStateMachine.TryApply(appointment.Status, AppointmentAction.Reschedule, out var next))
        {
            return AppointmentEndpoints.InvalidTransition(appointment.Status);
        }

        var policy = await UnitPolicyEndpoints.LoadAsync(db, unit.UnitId, cancellationToken);
        var start = request.StartsAt!.Value.ToUniversalTime();
        if (TooSoon(appointment.StartsAt, policy, now) || TooSoon(start, policy, now))
        {
            return await NoticeRejectedAsync(policy, unit, units, cancellationToken);
        }

        var interval = new Interval(start, start + (appointment.EndsAt - appointment.StartsAt));
        if (await AppointmentEndpoints.CheckBookableAsync(unit, appointment.ClinicianUserId, appointment.ServiceId, interval, checkEnablement: false, db, catalog, memberships, cancellationToken) is { } rejected)
        {
            return rejected;
        }

        var previousStart = appointment.StartsAt;
        (appointment.StartsAt, appointment.EndsAt, appointment.Status) = (interval.Start, interval.End, next);
        AppointmentEndpoints.Touch(appointment, unit, now);
        if (await AppointmentEndpoints.TrySaveAsync(db, (transaction, token) => notifications.OnRescheduledAsync(transaction, appointment, previousStart, unit.Zone, token), cancellationToken) is { } conflict)
        {
            return conflict;
        }

        return Results.Ok(await ToDetailedAsync(appointment, policy, unit, units, cancellationToken));
    }

    /// <summary>The appointment only when it belongs to the linked patient. Another patient's appointment looks like a missing one.</summary>
    private static async Task<(Appointment Appointment, ActiveUnit Unit)?> FindOwnAsync(Guid id, SchedulingAccess access, SchedulingDbContext db, CancellationToken cancellationToken)
    {
        if (await access.ResolveOwnPatientAsync(cancellationToken) is not { } patientId)
        {
            return null;
        }

        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id && a.PatientId == patientId, cancellationToken);
        if (appointment is null || await access.ResolveUnitOfTenantAsync(appointment.UnitId, cancellationToken) is not { } unit)
        {
            return null;
        }

        return (appointment, unit);
    }

    /// <summary>True when the moment is inside the minimum advance window of the unit (now plus notice hours).</summary>
    private static bool TooSoon(DateTimeOffset startsAt, UnitPolicy policy, DateTimeOffset now) =>
        now > startsAt - TimeSpan.FromHours(policy.MinNoticeHours);

    private static async Task<IResult> NoticeRejectedAsync(UnitPolicy policy, ActiveUnit unit, IUnitDirectory units, CancellationToken cancellationToken)
    {
        var phone = (await FindUnitAsync(unit, units, cancellationToken))?.Phone;
        return SchedulingResults.Unprocessable(
            NoticeCode,
            $"Changes are allowed up to {policy.MinNoticeHours} hours before the appointment.",
            new Dictionary<string, object?> { ["unitPhone"] = phone });
    }

    private static async Task<UnitSummary?> FindUnitAsync(ActiveUnit unit, IUnitDirectory units, CancellationToken cancellationToken)
    {
        var found = await units.FindUnitsAsync(unit.TenantId, [unit.UnitId], cancellationToken);
        return found.Count == 0 ? null : found[0];
    }

    private static async Task<SelfAppointmentResponse> ToDetailedAsync(Appointment a, UnitPolicy policy, ActiveUnit unit, IUnitDirectory units, CancellationToken cancellationToken)
    {
        var info = await FindUnitAsync(unit, units, cancellationToken);
        return ToResponse(a, policy.MinNoticeHours) with { UnitName = info?.Name, UnitPhone = info?.Phone };
    }

    private static SelfAppointmentResponse ToResponse(Appointment a, int minNoticeHours) =>
        new(a.Id, a.UnitId, a.ClinicianUserId, a.ServiceId, a.ServiceName, a.StartsAt, a.EndsAt, a.Status.ToString(), a.StartsAt - TimeSpan.FromHours(minNoticeHours));
}
