using System.Net;
using Clinical.Catalog.Services;
using Clinical.IntegrationTests.Support;
using Clinical.Payments;
using Clinical.Scheduling.Appointments;

namespace Clinical.IntegrationTests.Payments;

[Collection(ApiTestGroup.Name)]
public sealed class PaymentsEndpointTests(ApiFixture api) : PaymentsTestBase(api)
{
    [Fact]
    public async Task First_read_creates_the_charge_from_the_catalog_price_and_is_stable()
    {
        var (scene, appointment) = await NewBookedSceneAsync();

        var first = await ChargeOkAsync(scene.Secretary.Token, appointment.Id);
        var second = await ChargeOkAsync(scene.Admin.Token, appointment.Id);

        Assert.Equal((ServiceCents, "BRL", "pending", ServiceCents), (first.AmountCents, first.Currency, first.Status, first.BalanceCents));
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM payments.charges WHERE appointment_id = @a", ("a", appointment.Id)));
    }

    [Fact]
    public async Task Price_change_after_the_charge_exists_does_not_touch_it()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        await ChargeOkAsync(scene.Secretary.Token, appointment.Id);

        var update = await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{scene.ServiceId}", scene.Admin.Token, new ServiceRequest($"Renamed {Guid.NewGuid():N}", 30, 200m));
        update.EnsureSuccessStatusCode();

        Assert.Equal(ServiceCents, (await ChargeOkAsync(scene.Secretary.Token, appointment.Id)).AmountCents);
    }

    [Fact]
    public async Task Price_is_frozen_at_first_use_not_at_booking()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        (await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{scene.ServiceId}", scene.Admin.Token, new ServiceRequest($"Renamed {Guid.NewGuid():N}", 30, 150.55m))).EnsureSuccessStatusCode();

        Assert.Equal(15_055L, (await ChargeOkAsync(scene.Secretary.Token, appointment.Id)).AmountCents);
    }

    [Fact]
    public async Task Partial_payment_then_the_rest_settles_the_charge()
    {
        var (scene, appointment) = await NewBookedSceneAsync();

        var partial = await PayOkAsync(scene.Secretary.Token, appointment.Id, 4_000);
        var settled = await PayOkAsync(scene.Admin.Token, appointment.Id, 6_000, "pix_offline");

        Assert.Equal(("partially_paid", 6_000L), (partial.Status, partial.BalanceCents));
        Assert.Equal(("paid", 0L, 2), (settled.Status, settled.BalanceCents, settled.Payments.Count));
        Assert.Equal(scene.Secretary.UserId, partial.Payments[0].RecordedBy);
    }

    [Fact]
    public async Task Payment_keeps_note_and_receipt_reference_text()
    {
        var (scene, appointment) = await NewBookedSceneAsync();

        var response = await ReadAsync<ChargeResponse>(await PayAsync(scene.Secretary.Token, appointment.Id, 2_500, "card_machine_credit", "  paid by parent ", "NSU 123456"), HttpStatusCode.Created);

        var payment = Assert.Single(response.Payments);
        Assert.Equal(("card_machine_credit", "paid by parent", "NSU 123456"), (payment.Method, payment.Note, payment.ReceiptReference));
    }

    [Fact]
    public async Task Payment_above_the_balance_is_422_and_nothing_is_saved()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        await PayOkAsync(scene.Secretary.Token, appointment.Id, 4_000);

        var code = await CodeOfAsync(await PayAsync(scene.Secretary.Token, appointment.Id, 6_001), HttpStatusCode.UnprocessableEntity);

        Assert.Equal("exceeds_balance", code);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM payments.payments p JOIN payments.charges c ON c.id = p.charge_id WHERE c.appointment_id = @a", ("a", appointment.Id)));
    }

    [Theory]
    [InlineData("cash", 0)]
    [InlineData("cash", -5)]
    [InlineData("barter", 100)]
    [InlineData("Cash", 100)]
    public async Task Invalid_method_or_amount_is_422(string method, long cents)
    {
        var (scene, appointment) = await NewBookedSceneAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PayAsync(scene.Secretary.Token, appointment.Id, cents, method)).StatusCode);
    }

    [Fact]
    public async Task Overlong_note_or_reference_is_422()
    {
        var (scene, appointment) = await NewBookedSceneAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PayAsync(scene.Secretary.Token, appointment.Id, 100, note: new string('n', 201))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PayAsync(scene.Secretary.Token, appointment.Id, 100, reference: new string('r', 61))).StatusCode);
    }

    [Fact]
    public async Task Concurrent_payments_never_pass_the_total()
    {
        var (scene, appointment) = await NewBookedSceneAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => PayAsync(scene.Secretary.Token, appointment.Id, 3_000)));

        Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity));
        Assert.Equal(9_000L, (await ChargeOkAsync(scene.Secretary.Token, appointment.Id)).PaidCents);
    }

    [Fact]
    public async Task Cancelled_appointment_takes_no_new_payment_but_still_accepts_a_refund()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        var paid = await PayOkAsync(scene.Secretary.Token, appointment.Id, 10_000);
        (await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{appointment.Id}/cancel", new CancelRequest("clinic", "Clinician is ill"))).EnsureSuccessStatusCode();

        var blocked = await PayAsync(scene.Secretary.Token, appointment.Id, 100);
        var refunded = await ReadAsync<ChargeResponse>(await RefundAsync(scene.Secretary.Token, paid.Payments[0].Id, 10_000, "Appointment cancelled"), HttpStatusCode.Created);

        Assert.Equal("appointment_not_payable", await CodeOfAsync(blocked, HttpStatusCode.UnprocessableEntity));
        Assert.Equal("refunded", refunded.Status);
        Assert.Equal("refunded", (await ChargeOkAsync(scene.Secretary.Token, appointment.Id)).Status);
    }

    [Fact]
    public async Task Partial_refund_records_who_when_and_why_and_frees_the_balance()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        var paid = await PayOkAsync(scene.Secretary.Token, appointment.Id, 10_000);

        var refunded = await ReadAsync<ChargeResponse>(await RefundAsync(scene.Admin.Token, paid.Payments[0].Id, 2_500, "Discount agreed"), HttpStatusCode.Created);

        var refund = Assert.Single(Assert.Single(refunded.Payments).Refunds);
        Assert.Equal(("partially_refunded", 2_500L, 7_500L), (refunded.Status, refunded.BalanceCents, refunded.Payments[0].RefundableCents));
        Assert.Equal((2_500L, "Discount agreed", scene.Admin.UserId), (refund.AmountCents, refund.Reason, refund.RefundedBy));
        Assert.True(refund.RefundedAt > DateTimeOffset.UtcNow.AddMinutes(-5));
    }

    [Fact]
    public async Task Refund_without_reason_or_above_the_paid_amount_is_422()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        var paid = await PayOkAsync(scene.Secretary.Token, appointment.Id, 5_000);
        var payment = paid.Payments[0].Id;
        await ReadAsync<ChargeResponse>(await RefundAsync(scene.Secretary.Token, payment, 3_000), HttpStatusCode.Created);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await RefundAsync(scene.Secretary.Token, payment, 100, null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await RefundAsync(scene.Secretary.Token, payment, 100, "   ")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await RefundAsync(scene.Secretary.Token, payment, 0)).StatusCode);
        Assert.Equal("exceeds_paid", await CodeOfAsync(await RefundAsync(scene.Secretary.Token, payment, 2_001), HttpStatusCode.UnprocessableEntity));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM payments.refunds WHERE payment_id = @p", ("p", payment)));
    }

    [Fact]
    public async Task Concurrent_refunds_never_pass_the_paid_amount()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        var paid = await PayOkAsync(scene.Secretary.Token, appointment.Id, 10_000);

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => RefundAsync(scene.Secretary.Token, paid.Payments[0].Id, 4_000)));

        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(8_000L, (await ChargeOkAsync(scene.Secretary.Token, appointment.Id)).RefundedCents);
    }

    [Fact]
    public async Task Unknown_ids_are_404()
    {
        var scene = await NewSceneAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(scene.Secretary.Token, ChargeUrl(Guid.NewGuid()))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PayAsync(scene.Secretary.Token, Guid.NewGuid(), 100)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RefundAsync(scene.Secretary.Token, Guid.NewGuid(), 100)).StatusCode);
    }

    [Fact]
    public async Task Ledger_lists_payments_and_refunds_with_totals_and_no_clinical_data()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        var paid = await PayOkAsync(scene.Secretary.Token, appointment.Id, 6_000);
        await PayOkAsync(scene.Secretary.Token, appointment.Id, 4_000, "pix_offline");
        await RefundAsync(scene.Secretary.Token, paid.Payments[0].Id, 1_000);
        var (from, to) = AroundNow();

        var ledger = await ReadAsync<LedgerResponse>(await LedgerAsync(scene.Secretary.Token, scene.Unit, from, to));

        var mine = ledger.Items.Where(item => item.AppointmentId == appointment.Id).ToList();
        Assert.Equal(3, mine.Count);
        Assert.Equal(2, mine.Count(item => item.Kind == "payment"));
        var refund = Assert.Single(mine, item => item.Kind == "refund");
        Assert.Equal(("cash", 1_000L, paid.Payments[0].Id), (refund.Method, refund.AmountCents, refund.PaymentId));
        Assert.All(mine, item => Assert.Equal(("Maria Souza", scene.PatientId, scene.Secretary.UserId), (item.PatientName, item.PatientId, item.RegisteredBy)));
        Assert.True(ledger.TotalItems >= 3);
        var cash = Assert.Single(ledger.TotalsByMethod, total => total.Method == "cash");
        Assert.True(cash.PaidCents >= 6_000 && cash.RefundedCents >= 1_000);
        Assert.Equal(4, ledger.TotalsByMethod.Count);
    }

    [Fact]
    public async Task Ledger_pages_and_orders_newest_first()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        foreach (var _ in Enumerable.Range(0, 3))
        {
            await PayOkAsync(scene.Secretary.Token, appointment.Id, 1_000);
        }

        var (from, to) = AroundNow();
        var first = await ReadAsync<LedgerResponse>(await LedgerAsync(scene.Secretary.Token, scene.Unit, from, to, "&page=1&pageSize=2"));
        var second = await ReadAsync<LedgerResponse>(await LedgerAsync(scene.Secretary.Token, scene.Unit, from, to, "&page=2&pageSize=2"));

        Assert.Equal(2, first.Items.Count);
        Assert.NotEmpty(second.Items);
        Assert.Equal(first.Items.OrderByDescending(i => i.OccurredAt).Select(i => i.Id), first.Items.Select(i => i.Id));
        Assert.Empty(first.Items.Select(i => i.Id).Intersect(second.Items.Select(i => i.Id)));
    }

    [Fact]
    public async Task Ledger_survives_absurd_paging_values()
    {
        var scene = await NewSceneAsync();
        var (from, to) = AroundNow();

        var huge = await ReadAsync<LedgerResponse>(await LedgerAsync(scene.Secretary.Token, scene.Unit, from, to, $"&page={int.MaxValue}&pageSize={int.MaxValue}"));
        var negative = await ReadAsync<LedgerResponse>(await LedgerAsync(scene.Secretary.Token, scene.Unit, from, to, "&page=-3&pageSize=-1"));

        Assert.Empty(huge.Items);
        Assert.Equal((1, 1), (negative.Page, negative.PageSize));
    }

    [Fact]
    public async Task Ledger_window_over_31_days_or_unordered_is_400()
    {
        var scene = await NewSceneAsync();
        var now = DateTimeOffset.UtcNow;

        Assert.Equal(HttpStatusCode.BadRequest, (await LedgerAsync(scene.Secretary.Token, scene.Unit, now.AddDays(-40), now)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await LedgerAsync(scene.Secretary.Token, scene.Unit, now, now.AddDays(-1))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LedgerAsync(scene.Secretary.Token, scene.Unit, now.AddDays(-31), now)).StatusCode);
    }

    [Fact]
    public async Task Ledger_of_another_unit_is_404()
    {
        var scene = await NewSceneAsync();
        var (from, to) = AroundNow();

        Assert.Equal(HttpStatusCode.NotFound, (await LedgerAsync(scene.Secretary.Token, Database.UnitsOfA[1], from, to)).StatusCode);
    }
}
