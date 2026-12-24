using Clinical.SharedKernel.Persistence;

namespace Clinical.Payments;

/// <summary>How the money reached the unit. Counter methods only: there is no gateway in this module yet.</summary>
public enum PaymentMethod
{
    Cash,
    CardMachineCredit,
    CardMachineDebit,
    PixOffline,
}

/// <summary>Status derived from the money moved. Never stored.</summary>
public enum ChargeStatus
{
    Pending,
    PartiallyPaid,
    Paid,
    PartiallyRefunded,
    Refunded,
}

public enum PaymentError
{
    None,
    NotPositive,
    ExceedsBalance,
}

public enum RefundError
{
    None,
    NotPositive,
    ReasonRequired,
    ExceedsPaid,
}

/// <summary>Wire names (snake_case) of the enums. The database stores the same text.</summary>
public static class PaymentWire
{
    public static string Method(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "cash",
        PaymentMethod.CardMachineCredit => "card_machine_credit",
        PaymentMethod.CardMachineDebit => "card_machine_debit",
        PaymentMethod.PixOffline => "pix_offline",
        _ => throw new ArgumentOutOfRangeException(nameof(method)),
    };

    public static bool TryParseMethod(string? text, out PaymentMethod method)
    {
        foreach (var candidate in Enum.GetValues<PaymentMethod>())
        {
            if (string.Equals(Method(candidate), text, StringComparison.Ordinal))
            {
                method = candidate;
                return true;
            }
        }

        method = default;
        return false;
    }

    public static string Status(ChargeStatus status) => status switch
    {
        ChargeStatus.Pending => "pending",
        ChargeStatus.PartiallyPaid => "partially_paid",
        ChargeStatus.Paid => "paid",
        ChargeStatus.PartiallyRefunded => "partially_refunded",
        ChargeStatus.Refunded => "refunded",
        _ => throw new ArgumentOutOfRangeException(nameof(status)),
    };
}

/// <summary>
/// The amount owed for one appointment, frozen from the catalog price when created. Money is in cents (BRL).
/// Payments and refunds are append-only: a correction is a refund, never an edit.
/// </summary>
public sealed class Charge : ITenantOwned
{
    public const string Brl = "BRL";

    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid UnitId { get; set; }

    public Guid AppointmentId { get; set; }

    public Guid PatientId { get; set; }

    public Guid ServiceId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public long AmountCents { get; set; }

    public string Currency { get; set; } = Brl;

    public DateTimeOffset CreatedAt { get; set; }

    public Guid CreatedBy { get; set; }

    public List<Payment> Payments { get; } = [];

    public long PaidCents => Payments.Sum(payment => payment.AmountCents);

    public long RefundedCents => Payments.Sum(payment => payment.RefundedCents);

    /// <summary>Money the unit keeps: paid minus refunded.</summary>
    public long NetCents => PaidCents - RefundedCents;

    public long BalanceCents => AmountCents - NetCents;

    public ChargeStatus Status
    {
        get
        {
            var net = NetCents;
            if (AmountCents > 0 && net >= AmountCents)
            {
                return ChargeStatus.Paid;
            }

            if (net > 0)
            {
                return RefundedCents > 0 ? ChargeStatus.PartiallyRefunded : ChargeStatus.PartiallyPaid;
            }

            return PaidCents > 0 ? ChargeStatus.Refunded : ChargeStatus.Pending;
        }
    }

    /// <summary>Adds a counter payment unless it is not positive or passes the open balance.</summary>
    public PaymentError TryRegisterPayment(
        PaymentMethod method,
        long amountCents,
        string? note,
        string? receiptReference,
        Guid recordedBy,
        DateTimeOffset now,
        out Payment? payment)
    {
        payment = null;
        if (amountCents <= 0)
        {
            return PaymentError.NotPositive;
        }

        if (amountCents > BalanceCents)
        {
            return PaymentError.ExceedsBalance;
        }

        payment = new Payment
        {
            Id = Guid.CreateVersion7(),
            TenantId = TenantId,
            ChargeId = Id,
            Method = method,
            AmountCents = amountCents,
            Note = note,
            ReceiptReference = receiptReference,
            RecordedAt = now,
            RecordedBy = recordedBy,
        };
        Payments.Add(payment);
        return PaymentError.None;
    }
}

/// <summary>Money received at the counter. Immutable once saved.</summary>
public sealed class Payment : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid ChargeId { get; set; }

    public PaymentMethod Method { get; set; }

    public long AmountCents { get; set; }

    public string? Note { get; set; }

    /// <summary>Free text proof (slip number, card machine NSU). No file upload yet.</summary>
    public string? ReceiptReference { get; set; }

    public DateTimeOffset RecordedAt { get; set; }

    public Guid RecordedBy { get; set; }

    public List<Refund> Refunds { get; } = [];

    public long RefundedCents => Refunds.Sum(refund => refund.AmountCents);

    public long RefundableCents => AmountCents - RefundedCents;

    /// <summary>Records money handed back outside the system. Total or partial, with a mandatory reason.</summary>
    public RefundError TryRefund(long amountCents, string? reason, Guid refundedBy, DateTimeOffset now, out Refund? refund)
    {
        refund = null;
        if (amountCents <= 0)
        {
            return RefundError.NotPositive;
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return RefundError.ReasonRequired;
        }

        if (amountCents > RefundableCents)
        {
            return RefundError.ExceedsPaid;
        }

        refund = new Refund
        {
            Id = Guid.CreateVersion7(),
            TenantId = TenantId,
            PaymentId = Id,
            AmountCents = amountCents,
            Reason = reason.Trim(),
            RefundedAt = now,
            RefundedBy = refundedBy,
        };
        Refunds.Add(refund);
        return RefundError.None;
    }
}

/// <summary>Manual refund of part or all of one payment. Immutable once saved.</summary>
public sealed class Refund : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid PaymentId { get; set; }

    public long AmountCents { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTimeOffset RefundedAt { get; set; }

    public Guid RefundedBy { get; set; }
}
