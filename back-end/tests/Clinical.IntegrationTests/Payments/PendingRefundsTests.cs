using System.Net;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Payments;
using Clinical.Scheduling.Appointments;

namespace Clinical.IntegrationTests.Payments;

/// <summary>RN-12: a cancellation by the clinic with money kept becomes a manual pending refund, never an automatic one.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class PendingRefundsTests(ApiFixture api) : PaymentsTestBase(api)
{
    private Task<HttpResponseMessage> CancelAsync(string token, Guid appointment, string by) =>
        PostAsync(token, $"/api/scheduling/appointments/{appointment}/cancel", new CancelRequest(by, "Agenda change"));

    private Task<HttpResponseMessage> PendingAsync(string token, Guid unit) => GetAsync(token, $"/api/payments/refunds/pending?unitId={unit}");

    private Task<HttpResponseMessage> CountAsync(string token, Guid unit) => GetAsync(token, $"/api/payments/refunds/pending/count?unitId={unit}");

    private Task<long> RefundDueRowsAsync(Guid appointment) =>
        ScalarAsync<long>("SELECT count(*) FROM notifications.outbox_messages WHERE type = 'payment.refund_due' AND patient_id IS NULL AND payload->>'appointmentId' = @a", ("a", appointment.ToString()));

    [Fact]
    public async Task Clinic_cancellation_with_money_kept_is_pending_until_the_staff_refunds_it_all()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        var first = await PayOkAsync(scene.Secretary.Token, appointment.Id, 3_000, "cash");
        await PayOkAsync(scene.Secretary.Token, appointment.Id, 2_000, "pix_offline");
        await RefundAsync(scene.Secretary.Token, first.Payments[0].Id, 1_000);

        Assert.Equal(HttpStatusCode.OK, (await CancelAsync(scene.Secretary.Token, appointment.Id, "clinic")).StatusCode);

        var pending = await ReadAsync<PendingRefundsResponse>(await PendingAsync(scene.Secretary.Token, scene.Unit));
        var item = Assert.Single(pending.Items, i => i.AppointmentId == appointment.Id);
        Assert.Equal(4_000, item.DueCents);
        Assert.Equal(["cash:2000", "pix_offline:2000"], item.Payments.Select(p => $"{p.Method}:{p.RefundableCents}"));
        Assert.Equal(1L, await RefundDueRowsAsync(appointment.Id));
        var before = (await ReadAsync<PendingRefundCountResponse>(await CountAsync(scene.Secretary.Token, scene.Unit))).Count;
        Assert.Equal(pending.Count, before); // The unit is shared by other tests: compare, never hardcode.
        Assert.Equal(pending.Items.Sum(i => i.DueCents), pending.TotalDueCents);
        var charge = await ChargeOkAsync(scene.Secretary.Token, appointment.Id);
        Assert.Equal(1_000, charge.RefundedCents); // Nothing refunded automatically.

        foreach (var payment in item.Payments)
        {
            Assert.Equal(HttpStatusCode.Created, (await RefundAsync(scene.Secretary.Token, payment.PaymentId, payment.RefundableCents, "Cancelamento pela clinica")).StatusCode);
        }

        Assert.DoesNotContain((await ReadAsync<PendingRefundsResponse>(await PendingAsync(scene.Secretary.Token, scene.Unit))).Items, i => i.AppointmentId == appointment.Id);
        Assert.True((await ReadAsync<PendingRefundCountResponse>(await CountAsync(scene.Secretary.Token, scene.Unit))).Count < before);
    }

    [Theory]
    [InlineData("patient", 5_000L)]
    [InlineData("clinic", 0L)]
    public async Task Patient_cancellation_or_nothing_paid_is_not_pending_and_warns_nobody(string by, long paid)
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        if (paid > 0)
        {
            await PayOkAsync(scene.Secretary.Token, appointment.Id, paid);
        }

        Assert.Equal(HttpStatusCode.OK, (await CancelAsync(scene.Secretary.Token, appointment.Id, by)).StatusCode);

        var pending = await ReadAsync<PendingRefundsResponse>(await PendingAsync(scene.Secretary.Token, scene.Unit));
        Assert.DoesNotContain(pending.Items, i => i.AppointmentId == appointment.Id);
        Assert.Equal(0L, await RefundDueRowsAsync(appointment.Id));
    }

    [Fact]
    public async Task Paid_appointment_still_live_is_not_pending()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        await PayOkAsync(scene.Secretary.Token, appointment.Id, ServiceCents);

        var pending = await ReadAsync<PendingRefundsResponse>(await PendingAsync(scene.Secretary.Token, scene.Unit));

        Assert.DoesNotContain(pending.Items, i => i.AppointmentId == appointment.Id);
    }

    [Fact]
    public async Task Staff_of_another_org_gets_404_and_each_org_sees_only_its_own_pending_refunds()
    {
        var (sceneA, appointmentA) = await NewBookedSceneAsync(TenantA);
        var (sceneB, appointmentB) = await NewBookedSceneAsync(TenantB);
        foreach (var (scene, appointment) in new[] { (sceneA, appointmentA), (sceneB, appointmentB) })
        {
            await PayOkAsync(scene.Secretary.Token, appointment.Id, 1_000);
            Assert.Equal(HttpStatusCode.OK, (await CancelAsync(scene.Secretary.Token, appointment.Id, "clinic")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await PendingAsync(sceneA.Secretary.Token, sceneB.Unit)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CountAsync(sceneA.Admin.Token, sceneB.Unit)).StatusCode);
        var scenes = new Dictionary<Guid, Scene> { [TenantA] = sceneA, [TenantB] = sceneB };
        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant =>
            {
                var pending = await ReadAsync<PendingRefundsResponse>(await PendingAsync(scenes[tenant].Secretary.Token, scenes[tenant].Unit));
                return pending.Items.Select(i => i.AppointmentId).Where(id => id == appointmentA.Id || id == appointmentB.Id).ToList();
            },
            TenantA,
            [appointmentA.Id],
            TenantB,
            [appointmentB.Id]);
    }
}
