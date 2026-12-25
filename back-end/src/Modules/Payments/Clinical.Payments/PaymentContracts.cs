namespace Clinical.Payments;

public sealed record RegisterPaymentRequest(string Method, long AmountCents, string? Note, string? ReceiptReference);

public sealed record RefundRequest(long AmountCents, string Reason);

public sealed record RefundResponse(Guid Id, long AmountCents, string Reason, DateTimeOffset RefundedAt, Guid RefundedBy, string? RefundedByName);

public sealed record PaymentResponse(
    Guid Id,
    string Method,
    long AmountCents,
    long RefundedCents,
    long RefundableCents,
    string? Note,
    string? ReceiptReference,
    DateTimeOffset RecordedAt,
    Guid RecordedBy,
    string? RecordedByName,
    IReadOnlyList<RefundResponse> Refunds);

public sealed record ChargeResponse(
    Guid Id,
    Guid AppointmentId,
    Guid PatientId,
    string ServiceName,
    string Currency,
    long AmountCents,
    long PaidCents,
    long RefundedCents,
    long BalanceCents,
    string Status,
    DateTimeOffset CreatedAt,
    IReadOnlyList<PaymentResponse> Payments);

/// <summary>One line of the unit ledger. Financial facts only: no appointment time, no clinical data, no free text.</summary>
public sealed record LedgerItemResponse(
    string Kind,
    Guid Id,
    Guid PaymentId,
    Guid AppointmentId,
    Guid PatientId,
    string PatientName,
    string ServiceName,
    string Method,
    long AmountCents,
    DateTimeOffset OccurredAt,
    Guid RegisteredBy,
    string? RegisteredByName);

public sealed record MethodTotalResponse(string Method, long PaidCents, long RefundedCents);

public sealed record LedgerResponse(
    int Page,
    int PageSize,
    int TotalItems,
    IReadOnlyList<LedgerItemResponse> Items,
    IReadOnlyList<MethodTotalResponse> TotalsByMethod);

/// <summary>What is still to hand back on one payment, in its original method (RN-13).</summary>
public sealed record PendingRefundPaymentResponse(Guid PaymentId, string Method, long RefundableCents);

/// <summary>One appointment cancelled by the clinic that still holds money (RN-12). Financial facts only, no appointment time.</summary>
public sealed record PendingRefundResponse(
    Guid ChargeId,
    Guid AppointmentId,
    Guid PatientId,
    string PatientName,
    string ServiceName,
    long DueCents,
    IReadOnlyList<PendingRefundPaymentResponse> Payments);

public sealed record PendingRefundsResponse(int Count, long TotalDueCents, IReadOnlyList<PendingRefundResponse> Items);

public sealed record PendingRefundCountResponse(int Count);
