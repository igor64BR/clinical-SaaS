using Clinical.Patients.Contracts;
using Clinical.Payments.Persistence;
using Clinical.Scheduling.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Payments;

/// <summary>
/// Pending refunds (RN-12): appointments the clinic cancelled that still hold money (paid minus refunded &gt; 0). Derived on read,
/// no table of its own: the item leaves the list once the staff records the refunds of the whole amount.
/// </summary>
internal sealed class PendingRefundService(PaymentsDbContext db, IAppointmentDirectory appointments, IPatientDirectory patients)
{
    private const int Batch = 500;

    public async Task<IReadOnlyList<PendingRefundResponse>> ListAsync(PaymentScope scope, CancellationToken cancellationToken)
    {
        var charges = await db.Charges.AsNoTracking()
            .Include(charge => charge.Payments).ThenInclude(payment => payment.Refunds)
            .Where(charge => charge.UnitId == scope.UnitId
                && charge.Payments.Sum(p => p.AmountCents) > charge.Payments.SelectMany(p => p.Refunds).Sum(r => r.AmountCents))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        if (charges.Count == 0)
        {
            return [];
        }

        var cancelled = new HashSet<Guid>();
        foreach (var chunk in charges.Select(charge => charge.AppointmentId).Chunk(Batch))
        {
            cancelled.UnionWith(await appointments.FilterCancelledByClinicAsync(scope.TenantId, chunk, cancellationToken));
        }

        var due = charges.Where(charge => cancelled.Contains(charge.AppointmentId)).ToList();
        if (due.Count == 0)
        {
            return [];
        }

        var people = await patients.FindAsync(scope.TenantId, [.. due.Select(charge => charge.PatientId).Distinct()], cancellationToken);
        var names = people.ToDictionary(person => person.Id, person => person.SocialName ?? person.FullName);
        return [.. due
            .OrderBy(charge => charge.CreatedAt).ThenBy(charge => charge.Id)
            .Select(charge => new PendingRefundResponse(
                charge.Id,
                charge.AppointmentId,
                charge.PatientId,
                names.GetValueOrDefault(charge.PatientId, string.Empty),
                charge.ServiceName,
                charge.NetCents,
                [.. charge.Payments
                    .Where(payment => payment.RefundableCents > 0)
                    .OrderBy(payment => payment.RecordedAt).ThenBy(payment => payment.Id)
                    .Select(payment => new PendingRefundPaymentResponse(payment.Id, PaymentWire.Method(payment.Method), payment.RefundableCents))]))];
    }
}
