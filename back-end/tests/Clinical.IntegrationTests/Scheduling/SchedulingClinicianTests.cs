using System.Net;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling.Clinicians;

namespace Clinical.IntegrationTests.Scheduling;

/// <summary>GET /api/scheduling/clinicians: clinicians of the active unit, id and name only, tenant A x B.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class SchedulingClinicianTests(ApiFixture api) : SchedulingTestBase(api)
{
    private Task<HttpResponseMessage> ListAsync(string token, Guid unit) =>
        Client.SendAsync(HttpMethod.Get, $"/api/scheduling/clinicians?unitId={unit}", token);

    [Fact]
    public async Task Secretary_lists_clinicians_of_the_unit_without_other_roles()
    {
        var scene = await NewSceneAsync();

        var list = await ReadAsync<List<ClinicianResponse>>(await ListAsync(scene.Secretary.Token, scene.Unit));

        Assert.Contains(scene.Clinician.UserId, list.Select(c => c.Id));
        Assert.DoesNotContain(scene.Secretary.UserId, list.Select(c => c.Id));
        Assert.DoesNotContain(scene.Admin.UserId, list.Select(c => c.Id));
        Assert.All(list, c => Assert.False(string.IsNullOrWhiteSpace(c.Name)));
    }

    [Fact]
    public async Task Unit_of_another_org_answers_404_and_lists_stay_disjoint()
    {
        var victim = await NewSceneAsync(TenantB);
        var attacker = await NewSceneAsync(TenantA);

        var foreign = await ListAsync(attacker.Secretary.Token, victim.Unit);
        var ownA = await ReadAsync<List<ClinicianResponse>>(await ListAsync(attacker.Secretary.Token, attacker.Unit));
        var ownB = await ReadAsync<List<ClinicianResponse>>(await ListAsync(victim.Secretary.Token, victim.Unit));

        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.DoesNotContain(victim.Clinician.UserId, ownA.Select(c => c.Id));
        Assert.Contains(victim.Clinician.UserId, ownB.Select(c => c.Id));
        Assert.Empty(ownA.Select(c => c.Id).Intersect(ownB.Select(c => c.Id)));
    }

    [Fact]
    public async Task Anonymous_answers_401()
    {
        var response = await Client.GetAsync($"/api/scheduling/clinicians?unitId={UnitOf(TenantA)}", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
