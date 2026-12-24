using Clinical.Catalog.Contracts;
using Clinical.Identity.Contracts;
using Clinical.Notifications.Contracts;
using Clinical.Patients.Contracts;
using Clinical.Payments.Persistence;
using Clinical.Scheduling.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Clinical.Payments;

/// <summary>The caller and the unit every route works on. Permissions were granted for the active unit only.</summary>
internal sealed record PaymentScope(Guid TenantId, Guid UnitId, Guid UserId);

/// <summary>Charge lifecycle: on-demand creation with a frozen price, and the serialized money movements.</summary>
internal sealed class ChargeService(
    ICurrentUser currentUser,
    IAppointmentDirectory appointments,
    ICatalogDirectory catalog,
    IPatientDirectory patients,
    IMembershipDirectory members,
    INotificationOutbox outbox,
    PaymentsDbContext db,
    TimeProvider clock)
{
    public PaymentScope? Scope =>
        currentUser is { UserId: { } userId, TenantId: { } tenantId, UnitId: { } unitId } ? new PaymentScope(tenantId, unitId, userId) : null;

    /// <summary>The appointment of the active unit, or null (unknown, other tenant, other unit).</summary>
    public async Task<AppointmentSummary?> FindAppointmentAsync(PaymentScope scope, Guid appointmentId, CancellationToken cancellationToken)
    {
        var appointment = await appointments.FindAsync(scope.TenantId, appointmentId, cancellationToken);
        return appointment is { } found && found.UnitId == scope.UnitId ? found : null;
    }

    /// <summary>Loads the charge of the appointment, creating it from the catalog price on first use. Null when the service has no active catalog entry.</summary>
    public async Task<Charge?> GetOrCreateAsync(PaymentScope scope, AppointmentSummary appointment, CancellationToken cancellationToken)
    {
        if (await LoadByAppointmentAsync(appointment.Id, cancellationToken) is { } existing)
        {
            return existing;
        }

        var service = await catalog.FindActiveServiceAsync(scope.TenantId, appointment.ServiceId, cancellationToken);
        if (service is null)
        {
            return null;
        }

        var charge = new Charge
        {
            Id = Guid.CreateVersion7(),
            TenantId = scope.TenantId,
            UnitId = appointment.UnitId,
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            ServiceId = appointment.ServiceId,
            ServiceName = appointment.ServiceName,
            AmountCents = checked((long)Math.Round(service.Price * 100m, MidpointRounding.AwayFromZero)),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = scope.UserId,
        };
        db.Charges.Add(charge);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return charge;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two first reads raced: the other request won, its charge is the one.
            db.Entry(charge).State = EntityState.Detached;
            return await LoadByAppointmentAsync(appointment.Id, cancellationToken);
        }
    }

    /// <summary>
    /// Runs a money movement alone per charge: an advisory lock (no UPDATE grant needed) serializes the balance check and the insert.
    /// The charge is read again under the lock, so the check never uses a stale balance.
    /// </summary>
    public async Task<IResult> InChargeLockAsync(Guid chargeId, Func<Charge?, Task<IResult>> action, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({chargeId.ToString()}, 0))", cancellationToken);
        db.ChangeTracker.Clear();
        var charge = await db.Charges.Include(entity => entity.Payments).ThenInclude(payment => payment.Refunds)
            .FirstOrDefaultAsync(entity => entity.Id == chargeId, cancellationToken);
        var result = await action(charge);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<ChargeResponse> ToResponseAsync(Guid tenantId, Charge charge, CancellationToken cancellationToken)
    {
        var staff = charge.Payments.SelectMany(payment => payment.Refunds.Select(refund => refund.RefundedBy).Append(payment.RecordedBy)).Distinct().ToList();
        var names = staff.Count == 0 ? new Dictionary<Guid, string>() : await members.FindNamesAsync(tenantId, staff, cancellationToken);
        string? NameOf(Guid user) => names.TryGetValue(user, out var name) ? name : null;

        var payments = charge.Payments
            .OrderBy(payment => payment.RecordedAt).ThenBy(payment => payment.Id)
            .Select(payment => new PaymentResponse(
                payment.Id,
                PaymentWire.Method(payment.Method),
                payment.AmountCents,
                payment.RefundedCents,
                payment.RefundableCents,
                payment.Note,
                payment.ReceiptReference,
                payment.RecordedAt,
                payment.RecordedBy,
                NameOf(payment.RecordedBy),
                [.. payment.Refunds.OrderBy(refund => refund.RefundedAt).ThenBy(refund => refund.Id)
                    .Select(refund => new RefundResponse(refund.Id, refund.AmountCents, refund.Reason, refund.RefundedAt, refund.RefundedBy, NameOf(refund.RefundedBy)))]))
            .ToList();
        return new ChargeResponse(
            charge.Id,
            charge.AppointmentId,
            charge.PatientId,
            charge.ServiceName,
            charge.Currency,
            charge.AmountCents,
            charge.PaidCents,
            charge.RefundedCents,
            charge.BalanceCents,
            PaymentWire.Status(charge.Status),
            charge.CreatedAt,
            payments);
    }

    /// <summary>Queues the receipt on the transaction of the money movement, so both commit or neither does.</summary>
    public Task EnqueueReceiptAsync(Charge charge, string type, Guid entryId, long amountCents, PaymentMethod method, CancellationToken cancellationToken)
    {
        var transaction = db.Database.CurrentTransaction?.GetDbTransaction()
            ?? throw new InvalidOperationException("A receipt needs the open money transaction.");
        return outbox.EnqueueAsync(
            transaction,
            charge.TenantId,
            new OutboxMessage(
                type,
                charge.PatientId,
                charge.UnitId,
                new Dictionary<string, string>
                {
                    [NotificationPayload.AppointmentId] = charge.AppointmentId.ToString(),
                    [NotificationPayload.AmountCents] = amountCents.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    [NotificationPayload.Method] = PaymentWire.Method(method),
                },
                DedupKey: $"{(type == NotificationTypes.PaymentReceipt ? "payment" : "refund")}:{entryId}"),
            cancellationToken);
    }

    public void AddNew(Payment payment) => db.Payments.Add(payment);

    public void AddNew(Refund refund) => db.Refunds.Add(refund);

    public Task<int> SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public async Task<LedgerResponse> LedgerAsync(PaymentScope scope, DateTimeOffset windowStart, DateTimeOffset windowEnd, int page, int pageSize, CancellationToken cancellationToken)
    {
        var payments =
            from payment in db.Payments.AsNoTracking()
            join charge in db.Charges.AsNoTracking() on payment.ChargeId equals charge.Id
            where charge.UnitId == scope.UnitId && payment.RecordedAt >= windowStart && payment.RecordedAt < windowEnd
            select new LedgerRow { Kind = "payment", Id = payment.Id, PaymentId = payment.Id, AppointmentId = charge.AppointmentId, PatientId = charge.PatientId, ServiceName = charge.ServiceName, Method = payment.Method, AmountCents = payment.AmountCents, OccurredAt = payment.RecordedAt, RegisteredBy = payment.RecordedBy };
        var refunds =
            from refund in db.Refunds.AsNoTracking()
            join payment in db.Payments.AsNoTracking() on refund.PaymentId equals payment.Id
            join charge in db.Charges.AsNoTracking() on payment.ChargeId equals charge.Id
            where charge.UnitId == scope.UnitId && refund.RefundedAt >= windowStart && refund.RefundedAt < windowEnd
            select new LedgerRow { Kind = "refund", Id = refund.Id, PaymentId = payment.Id, AppointmentId = charge.AppointmentId, PatientId = charge.PatientId, ServiceName = charge.ServiceName, Method = payment.Method, AmountCents = refund.AmountCents, OccurredAt = refund.RefundedAt, RegisteredBy = refund.RefundedBy };

        var all = payments.Concat(refunds);
        var total = await all.CountAsync(cancellationToken);
        var rows = await all.OrderByDescending(row => row.OccurredAt).ThenBy(row => row.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        var paid = await payments.GroupBy(row => row.Method).Select(group => new { Method = group.Key, Cents = group.Sum(row => row.AmountCents) }).ToListAsync(cancellationToken);
        var refunded = await refunds.GroupBy(row => row.Method).Select(group => new { Method = group.Key, Cents = group.Sum(row => row.AmountCents) }).ToListAsync(cancellationToken);
        var totals = Enum.GetValues<PaymentMethod>()
            .Select(method => new MethodTotalResponse(
                PaymentWire.Method(method),
                paid.Where(entry => entry.Method == method).Sum(entry => entry.Cents),
                refunded.Where(entry => entry.Method == method).Sum(entry => entry.Cents)))
            .ToList();

        var patientIds = rows.Select(row => row.PatientId).Distinct().ToList();
        var people = patientIds.Count == 0 ? [] : await patients.FindAsync(scope.TenantId, patientIds, cancellationToken);
        var names = people.ToDictionary(person => person.Id, person => person.SocialName ?? person.FullName);
        var staffIds = rows.Select(row => row.RegisteredBy).Distinct().ToList();
        var staff = staffIds.Count == 0 ? new Dictionary<Guid, string>() : await members.FindNamesAsync(scope.TenantId, staffIds, cancellationToken);

        var items = rows.Select(row => new LedgerItemResponse(
            row.Kind,
            row.Id,
            row.PaymentId,
            row.AppointmentId,
            row.PatientId,
            names.GetValueOrDefault(row.PatientId, string.Empty),
            row.ServiceName,
            PaymentWire.Method(row.Method),
            row.AmountCents,
            row.OccurredAt,
            row.RegisteredBy,
            staff.GetValueOrDefault(row.RegisteredBy))).ToList();
        return new LedgerResponse(page, pageSize, total, items, totals);
    }

    private sealed class LedgerRow
    {
        public string Kind { get; init; } = string.Empty;

        public Guid Id { get; init; }

        public Guid PaymentId { get; init; }

        public Guid AppointmentId { get; init; }

        public Guid PatientId { get; init; }

        public string ServiceName { get; init; } = string.Empty;

        public PaymentMethod Method { get; init; }

        public long AmountCents { get; init; }

        public DateTimeOffset OccurredAt { get; init; }

        public Guid RegisteredBy { get; init; }
    }

    public DateTimeOffset Now() => clock.GetUtcNow();

    public Task<Charge?> LoadByAppointmentAsync(Guid appointmentId, CancellationToken cancellationToken) =>
        db.Charges.Include(charge => charge.Payments).ThenInclude(payment => payment.Refunds)
            .FirstOrDefaultAsync(charge => charge.AppointmentId == appointmentId, cancellationToken);

    public Task<Payment?> FindPaymentAsync(Guid paymentId, CancellationToken cancellationToken) =>
        db.Payments.AsNoTracking().FirstOrDefaultAsync(payment => payment.Id == paymentId, cancellationToken);

    public async Task<Charge?> FindChargeOfUnitAsync(PaymentScope scope, Guid chargeId, CancellationToken cancellationToken) =>
        await db.Charges.AsNoTracking().FirstOrDefaultAsync(charge => charge.Id == chargeId && charge.UnitId == scope.UnitId, cancellationToken);
}
