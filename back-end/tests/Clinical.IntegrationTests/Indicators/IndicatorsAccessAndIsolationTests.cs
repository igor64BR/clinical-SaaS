using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.Indicators;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling;

namespace Clinical.IntegrationTests.Indicators;

[Collection(ApiTestGroup.Name)]
public sealed class IndicatorsAccessAndIsolationTests(ApiFixture api) : IndicatorsTestBase(api)
{
    [Fact]
    public async Task Account_without_a_role_in_the_unit_gets_403_on_every_route()
    {
        var (_, email) = await NewUserAsync();
        var token = (await Client.LoginOkAsync(email)).AccessToken;

        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, Url + "?period=month", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, Url + "/preferences", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Put, Url + "/preferences", token, new IndicatorPreferencesRequest("month", null, null, null, null))).StatusCode);
    }

    [Fact]
    public async Task Anonymous_gets_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync(Url + "?period=month", Ct)).StatusCode);
    }

    [Fact]
    public async Task Admin_secretary_and_clinician_may_read()
    {
        var scene = await NewSceneAsync();

        foreach (var actor in new[] { scene.Admin, scene.Secretary, scene.Clinician })
        {
            Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Get, Url + "?period=week", actor.Token)).StatusCode);
        }
    }

    [Fact]
    public async Task Another_org_sees_none_of_the_numbers_of_the_org_that_owns_the_data()
    {
        var victim = await NewSceneAsync(TenantA);
        var day = FarTuesday();
        await SeedAsync(victim, day, 9, 0, AppointmentStatus.Completed, paidCents: 10_000);
        var attacker = await NewSceneAsync(TenantB);

        var owner = await IndicatorsOkAsync(victim.Secretary.Token, Custom(day, day, $"&serviceId={victim.ServiceId}"));
        var plain = await IndicatorsOkAsync(attacker.Admin.Token, Custom(day, day));
        var withForeignFilters = await IndicatorsOkAsync(attacker.Admin.Token, Custom(day, day, $"&serviceId={victim.ServiceId}&clinicianUserId={victim.Clinician.UserId}"));
        var secretary = await IndicatorsOkAsync(attacker.Secretary.Token, Custom(day, day, $"&serviceId={victim.ServiceId}"));

        Assert.Equal(1, owner.Current.Scheduled);
        Assert.Equal((0, 0, 0), (plain.Current.Scheduled, plain.Current.Completed, plain.Current.NewPatients));
        Assert.Equal(0L, plain.Current.RevenueCents);
        Assert.True(withForeignFilters.Current.Suppressed);
        Assert.Equal(0, secretary.Current.Scheduled);
    }

    [Fact]
    public async Task Preferences_default_to_month_then_round_trip()
    {
        var scene = await NewSceneAsync();
        var token = scene.Admin.Token;
        var clinician = Guid.NewGuid();

        var fresh = await ReadPreferencesAsync(await Client.SendAsync(HttpMethod.Get, Url + "/preferences", token));
        var saved = await Client.SendAsync(HttpMethod.Put, Url + "/preferences", token, new IndicatorPreferencesRequest("quarter", clinician, null, null, null));
        var again = await ReadPreferencesAsync(await Client.SendAsync(HttpMethod.Get, Url + "/preferences", token));
        (await Client.SendAsync(HttpMethod.Put, Url + "/preferences", token, new IndicatorPreferencesRequest("custom", null, scene.ServiceId, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31)))).EnsureSuccessStatusCode();
        var custom = await ReadPreferencesAsync(await Client.SendAsync(HttpMethod.Get, Url + "/preferences", token));

        Assert.Equal(("month", null), (fresh.Period, fresh.ClinicianUserId));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(("quarter", (Guid?)clinician, (Guid?)null), (again.Period, again.ClinicianUserId, again.ServiceId));
        Assert.Equal(("custom", (Guid?)scene.ServiceId, (DateOnly?)new DateOnly(2027, 1, 1), (DateOnly?)new DateOnly(2027, 1, 31)), (custom.Period, custom.ServiceId, custom.From, custom.To));
        Assert.Null(custom.ClinicianUserId);
    }

    [Fact]
    public async Task Saving_a_calendar_period_drops_stale_custom_dates()
    {
        var scene = await NewSceneAsync();
        var token = scene.Admin.Token;
        (await Client.SendAsync(HttpMethod.Put, Url + "/preferences", token, new IndicatorPreferencesRequest("custom", null, null, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31)))).EnsureSuccessStatusCode();
        (await Client.SendAsync(HttpMethod.Put, Url + "/preferences", token, new IndicatorPreferencesRequest("week", null, null, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31)))).EnsureSuccessStatusCode();

        var saved = await ReadPreferencesAsync(await Client.SendAsync(HttpMethod.Get, Url + "/preferences", token));

        Assert.Equal(("week", (DateOnly?)null, (DateOnly?)null), (saved.Period, saved.From, saved.To));
    }

    [Fact]
    public async Task Invalid_preferences_give_400_and_keep_the_saved_value()
    {
        var scene = await NewSceneAsync();
        var token = scene.Admin.Token;
        (await Client.SendAsync(HttpMethod.Put, Url + "/preferences", token, new IndicatorPreferencesRequest("year", null, null, null, null))).EnsureSuccessStatusCode();

        var responses = new[]
        {
            await Client.SendAsync(HttpMethod.Put, Url + "/preferences", token, new IndicatorPreferencesRequest("decade", null, null, null, null)),
            await Client.SendAsync(HttpMethod.Put, Url + "/preferences", token, new IndicatorPreferencesRequest(null, null, null, null, null)),
            await Client.SendAsync(HttpMethod.Put, Url + "/preferences", token, new IndicatorPreferencesRequest("custom", null, null, null, null)),
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        Assert.Equal("year", (await ReadPreferencesAsync(await Client.SendAsync(HttpMethod.Get, Url + "/preferences", token))).Period);
    }

    [Fact]
    public async Task Each_org_reads_only_its_own_preferences()
    {
        var sceneA = await NewSceneAsync(TenantA);
        var sceneB = await NewSceneAsync(TenantB);
        var markerA = Guid.NewGuid();
        var markerB = Guid.NewGuid();
        (await Client.SendAsync(HttpMethod.Put, Url + "/preferences", sceneA.Admin.Token, new IndicatorPreferencesRequest("year", markerA, null, null, null))).EnsureSuccessStatusCode();
        (await Client.SendAsync(HttpMethod.Put, Url + "/preferences", sceneB.Admin.Token, new IndicatorPreferencesRequest("week", markerB, null, null, null))).EnsureSuccessStatusCode();
        var scenes = new Dictionary<Guid, Scene> { [TenantA] = sceneA, [TenantB] = sceneB };

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant =>
            {
                var saved = await ReadPreferencesAsync(await Client.SendAsync(HttpMethod.Get, Url + "/preferences", scenes[tenant].Admin.Token));
                return saved.ClinicianUserId is { } marker ? [marker] : [];
            },
            TenantA,
            [markerA],
            TenantB,
            [markerB]);
    }

    [Fact]
    public async Task Preferences_of_a_colleague_are_not_shared()
    {
        var scene = await NewSceneAsync();
        (await Client.SendAsync(HttpMethod.Put, Url + "/preferences", scene.Admin.Token, new IndicatorPreferencesRequest("year", null, null, null, null))).EnsureSuccessStatusCode();

        var colleague = await ReadPreferencesAsync(await Client.SendAsync(HttpMethod.Get, Url + "/preferences", scene.Secretary.Token));

        Assert.Equal("month", colleague.Period);
    }
}
