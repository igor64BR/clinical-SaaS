using Clinical.Payments;

namespace Clinical.IntegrationTests.Payments;

/// <summary>Pure domain rules: balance, partial payments, excess, refund limits and the derived status.</summary>
public sealed class ChargeTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 2, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Staff = Guid.NewGuid();

    private static Charge NewCharge(long amount = 15_000) => new() { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), AmountCents = amount };

    private static Payment Pay(Charge charge, long cents, PaymentMethod method = PaymentMethod.Cash)
    {
        Assert.Equal(PaymentError.None, charge.TryRegisterPayment(method, cents, null, null, Staff, Now, out var payment));
        return payment!;
    }

    [Fact]
    public void New_charge_is_pending_with_the_whole_amount_open()
    {
        var charge = NewCharge();

        Assert.Equal((ChargeStatus.Pending, 15_000L), (charge.Status, charge.BalanceCents));
    }

    [Fact]
    public void Partial_payment_leaves_the_rest_open()
    {
        var charge = NewCharge();

        Pay(charge, 5_000);

        Assert.Equal((ChargeStatus.PartiallyPaid, 10_000L), (charge.Status, charge.BalanceCents));
    }

    [Fact]
    public void Several_payments_up_to_the_total_make_it_paid()
    {
        var charge = NewCharge();

        Pay(charge, 5_000);
        Pay(charge, 10_000, PaymentMethod.PixOffline);

        Assert.Equal((ChargeStatus.Paid, 0L), (charge.Status, charge.BalanceCents));
    }

    [Fact]
    public void Payment_above_the_balance_is_rejected_and_changes_nothing()
    {
        var charge = NewCharge();
        Pay(charge, 5_000);

        var error = charge.TryRegisterPayment(PaymentMethod.Cash, 10_001, null, null, Staff, Now, out var payment);

        Assert.Equal(PaymentError.ExceedsBalance, error);
        Assert.Null(payment);
        Assert.Single(charge.Payments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Payment_must_be_positive(long cents)
    {
        Assert.Equal(PaymentError.NotPositive, NewCharge().TryRegisterPayment(PaymentMethod.Cash, cents, null, null, Staff, Now, out _));
    }

    [Fact]
    public void Free_charge_takes_no_payment_and_stays_pending()
    {
        var charge = NewCharge(0);

        Assert.Equal(PaymentError.ExceedsBalance, charge.TryRegisterPayment(PaymentMethod.Cash, 1, null, null, Staff, Now, out _));
        Assert.Equal(ChargeStatus.Pending, charge.Status);
    }

    [Fact]
    public void Partial_refund_makes_it_partially_refunded_and_frees_balance()
    {
        var charge = NewCharge();
        var payment = Pay(charge, 15_000);

        Assert.Equal(RefundError.None, payment.TryRefund(4_000, "Service not done", Staff, Now, out var refund));

        Assert.Equal("Service not done", refund!.Reason);
        Assert.Equal((ChargeStatus.PartiallyRefunded, 4_000L, 11_000L), (charge.Status, charge.BalanceCents, payment.RefundableCents));
    }

    [Fact]
    public void Full_refund_makes_it_refunded()
    {
        var charge = NewCharge();
        var payment = Pay(charge, 15_000);

        payment.TryRefund(15_000, "Cancelled", Staff, Now, out _);

        Assert.Equal(ChargeStatus.Refunded, charge.Status);
    }

    [Fact]
    public void Refund_above_what_was_paid_is_rejected_even_across_two_refunds()
    {
        var charge = NewCharge();
        var payment = Pay(charge, 10_000);
        payment.TryRefund(6_000, "First", Staff, Now, out _);

        var error = payment.TryRefund(4_001, "Second", Staff, Now, out var refund);

        Assert.Equal((RefundError.ExceedsPaid, true), (error, refund is null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Refund_needs_a_reason(string? reason)
    {
        var payment = Pay(NewCharge(), 1_000);

        Assert.Equal(RefundError.ReasonRequired, payment.TryRefund(100, reason, Staff, Now, out _));
    }

    [Fact]
    public void Refund_must_be_positive()
    {
        var payment = Pay(NewCharge(), 1_000);

        Assert.Equal(RefundError.NotPositive, payment.TryRefund(0, "x", Staff, Now, out _));
    }

    [Fact]
    public void Paying_again_after_a_refund_can_make_it_paid_again()
    {
        var charge = NewCharge();
        var payment = Pay(charge, 15_000);
        payment.TryRefund(15_000, "Wrong card", Staff, Now, out _);

        Pay(charge, 15_000, PaymentMethod.CardMachineDebit);

        Assert.Equal(ChargeStatus.Paid, charge.Status);
    }

    [Theory]
    [InlineData(PaymentMethod.Cash, "cash")]
    [InlineData(PaymentMethod.CardMachineCredit, "card_machine_credit")]
    [InlineData(PaymentMethod.CardMachineDebit, "card_machine_debit")]
    [InlineData(PaymentMethod.PixOffline, "pix_offline")]
    public void Method_wire_names_round_trip(PaymentMethod method, string wire)
    {
        Assert.Equal(wire, PaymentWire.Method(method));
        Assert.True(PaymentWire.TryParseMethod(wire, out var parsed));
        Assert.Equal(method, parsed);
    }

    [Theory]
    [InlineData("Cash")]
    [InlineData("pix")]
    [InlineData(null)]
    public void Unknown_method_is_not_parsed(string? wire) => Assert.False(PaymentWire.TryParseMethod(wire, out _));
}
