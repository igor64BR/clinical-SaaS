using System.Net;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Payments;

/// <summary>Clinician has no payments permission (financial data is operational): every route answers an audited 403.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class PaymentsAccessTests(ApiFixture api) : PaymentsTestBase(api)
{
    [Fact]
    public async Task Clinician_gets_403_on_every_route_and_each_denial_is_audited()
    {
        var (scene, appointment) = await NewBookedSceneAsync();
        var paid = await PayOkAsync(scene.Secretary.Token, appointment.Id, 5_000);
        var token = scene.Clinician.Token;
        var (from, to) = AroundNow();
        var before = await DeniedAsync(scene.Clinician.UserId);

        var responses = new[]
        {
            await GetAsync(token, ChargeUrl(appointment.Id)),
            await PayAsync(token, appointment.Id, 100),
            await RefundAsync(token, paid.Payments[0].Id, 100),
            await LedgerAsync(token, scene.Unit, from, to),
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
        Assert.Equal(before + 4, await DeniedAsync(scene.Clinician.UserId));
        Assert.Equal(5_000L, (await ChargeOkAsync(scene.Secretary.Token, appointment.Id)).PaidCents);
    }

    [Fact]
    public async Task Anonymous_gets_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync(ChargeUrl(Guid.NewGuid()), Ct)).StatusCode);
    }

    [Fact]
    public async Task Admin_and_secretary_hold_the_permissions()
    {
        var (scene, appointment) = await NewBookedSceneAsync();

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(scene.Admin.Token, ChargeUrl(appointment.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(scene.Secretary.Token, ChargeUrl(appointment.Id))).StatusCode);
    }

    private Task<long> DeniedAsync(Guid user) => ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u", ("u", user));
}
