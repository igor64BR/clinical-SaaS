namespace Clinical.Payments.Contracts;

/// <summary>Money totals other modules may ask about. Amounts only: no payment details, no patient data.</summary>
public interface IRevenueDirectory
{
    /// <summary>Net amount kept (paid minus refunded) across the appointments, in cents. Ids without a charge or owned by another tenant count as zero.</summary>
    Task<long> NetPaidCentsAsync(Guid tenantId, IReadOnlyCollection<Guid> appointmentIds, CancellationToken cancellationToken);
}
