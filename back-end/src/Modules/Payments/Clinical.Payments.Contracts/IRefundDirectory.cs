namespace Clinical.Payments.Contracts;

/// <summary>Money other modules may ask about. Amounts only: no payment details, no patient data.</summary>
public interface IRefundDirectory
{
    /// <summary>Net amount kept for the appointment (paid minus refunded), in cents. Zero when there is no charge or another tenant owns it.</summary>
    Task<long> NetPaidCentsAsync(Guid tenantId, Guid appointmentId, CancellationToken cancellationToken);
}
