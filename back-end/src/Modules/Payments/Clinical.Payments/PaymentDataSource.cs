using Clinical.Payments.Persistence;
using Clinical.SharedKernel.Privacy;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Payments;

/// <summary>Charges, payments and refunds of a patient in the data export. The records themselves are kept on erasure (fiscal duty).</summary>
internal sealed class PaymentDataSource(PaymentsDbContext db) : IPatientDataSource
{
    public string Section => "payments";

    public async Task<object> ExportAsync(Guid patientId, CancellationToken cancellationToken)
    {
        var charges = await db.Charges.AsNoTracking()
            .Include(charge => charge.Payments).ThenInclude(payment => payment.Refunds)
            .Where(charge => charge.PatientId == patientId)
            .OrderBy(charge => charge.CreatedAt).ThenBy(charge => charge.Id)
            .ToListAsync(cancellationToken);
        return charges.Select(charge => new
        {
            charge.Id,
            charge.AppointmentId,
            charge.ServiceName,
            charge.AmountCents,
            charge.Currency,
            Status = PaymentWire.Status(charge.Status),
            charge.CreatedAt,
            Payments = charge.Payments.OrderBy(payment => payment.RecordedAt).Select(payment => new
            {
                payment.Id,
                Method = PaymentWire.Method(payment.Method),
                payment.AmountCents,
                payment.ReceiptReference,
                payment.RecordedAt,
                Refunds = payment.Refunds.OrderBy(refund => refund.RefundedAt).Select(refund => new { refund.Id, refund.AmountCents, refund.Reason, refund.RefundedAt }).ToList(),
            }).ToList(),
        }).ToList();
    }
}
