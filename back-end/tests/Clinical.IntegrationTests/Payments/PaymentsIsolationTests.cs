using System.Net;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Payments;

namespace Clinical.IntegrationTests.Payments;

/// <summary>Tenant A x B on every payments endpoint (D-89). B owns the data, A attacks.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class PaymentsIsolationTests(ApiFixture api) : PaymentsTestBase(api)
{
    [Fact]
    public async Task Staff_of_another_org_gets_404_on_every_route_and_changes_nothing()
    {
        var (victim, appointment) = await NewBookedSceneAsync(TenantB);
        var paid = await PayOkAsync(victim.Secretary.Token, appointment.Id, 5_000);
        var (attacker, _) = await NewBookedSceneAsync(TenantA);
        var (from, to) = AroundNow();

        foreach (var token in new[] { attacker.Secretary.Token, attacker.Admin.Token })
        {
            var responses = new[]
            {
                await GetAsync(token, ChargeUrl(appointment.Id)),
                await PayAsync(token, appointment.Id, 100),
                await RefundAsync(token, paid.Payments[0].Id, 100),
                await LedgerAsync(token, victim.Unit, from, to),
            };

            Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        }

        var charge = await ChargeOkAsync(victim.Secretary.Token, appointment.Id);
        Assert.Equal((5_000L, 0L, 1), (charge.PaidCents, charge.RefundedCents, charge.Payments.Count));
    }

    [Fact]
    public async Task Staff_of_the_same_org_in_another_unit_gets_404()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        var otherUnit = Database.UnitsOfA[1];
        var (otherId, email) = await NewUserAsync(false, (TenantA, otherUnit, Clinical.Identity.Contracts.TeamRole.Secretary));
        var token = (await Client.LoginOkAsync(email)).AccessToken;
        var paid = await PayOkAsync(scene.Secretary.Token, appointment.Id, 1_000);

        Assert.NotEqual(Guid.Empty, otherId);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(token, ChargeUrl(appointment.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PayAsync(token, appointment.Id, 100)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RefundAsync(token, paid.Payments[0].Id, 100)).StatusCode);
    }

    [Fact]
    public async Task Each_org_sees_only_its_own_ledger_lines_with_the_shared_assertion()
    {
        var (sceneA, appointmentA) = await NewBookedSceneAsync(TenantA);
        var (sceneB, appointmentB) = await NewBookedSceneAsync(TenantB);
        var idsOfA = new[] { (await PayOkAsync(sceneA.Secretary.Token, appointmentA.Id, 1_000)).Payments[0].Id };
        var idsOfB = new[] { (await PayOkAsync(sceneB.Secretary.Token, appointmentB.Id, 2_000)).Payments[0].Id };
        var scenes = new Dictionary<Guid, Scene> { [TenantA] = sceneA, [TenantB] = sceneB };
        var (from, to) = AroundNow();

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant =>
            {
                var ledger = await ReadAsync<LedgerResponse>(await LedgerAsync(scenes[tenant].Secretary.Token, scenes[tenant].Unit, from, to, "&pageSize=100"));
                return ledger.Items.Where(i => i.Kind == "payment" && (idsOfA.Contains(i.Id) || idsOfB.Contains(i.Id))).Select(i => i.Id).ToList();
            },
            TenantA,
            idsOfA,
            TenantB,
            idsOfB);
    }
}
