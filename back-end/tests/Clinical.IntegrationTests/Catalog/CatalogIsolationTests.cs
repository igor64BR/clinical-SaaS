using System.Net;
using System.Net.Http.Json;
using Clinical.Catalog.Services;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Catalog;

/// <summary>Tenant A x B on every catalog endpoint (D-89).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class CatalogIsolationTests(ApiFixture api) : CatalogTestBase(api)
{
    private async Task<(string TokenA, ServiceResponse OfB)> ArrangeAsync()
    {
        var tokenB = await TokenAsync(TeamRole.Admin, TenantB);
        var ofB = await CreateOkAsync(tokenB, NewRequest("Isolated B " + Guid.NewGuid().ToString("N")));
        return (await TokenAsync(TeamRole.Admin, TenantA), ofB);
    }

    [Fact]
    public async Task Get_by_id_of_another_org_answers_404()
    {
        var (token, foreign) = await ArrangeAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, $"/api/catalog/services/{foreign.Id}", token)).StatusCode);
    }

    [Fact]
    public async Task Put_of_another_org_answers_404_and_changes_nothing()
    {
        var (token, foreign) = await ArrangeAsync();

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{foreign.Id}", token, new ServiceRequest("Hacked", 99, 1m));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(foreign.Name, await ScalarAsync<string>("SELECT name FROM catalog.services WHERE id = @id", ("id", foreign.Id)));
    }

    [Fact]
    public async Task Deactivate_and_activate_of_another_org_answer_404()
    {
        var (token, foreign) = await ArrangeAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Post, $"/api/catalog/services/{foreign.Id}/deactivate", token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Post, $"/api/catalog/services/{foreign.Id}/activate", token)).StatusCode);
        Assert.True(await ScalarAsync<bool>("SELECT is_active FROM catalog.services WHERE id = @id", ("id", foreign.Id)));
    }

    [Fact]
    public async Task Setting_clinicians_on_another_org_service_answers_404_and_writes_nothing()
    {
        var (token, foreign) = await ArrangeAsync();

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{foreign.Id}/clinicians", token, new ClinicianSetRequest(Database.UnitsOfA[0], [Guid.NewGuid()]));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM catalog.service_clinicians WHERE service_id = @id", ("id", foreign.Id)));
    }

    [Fact]
    public async Task Own_service_with_a_unit_of_another_org_answers_404_and_writes_nothing()
    {
        var tokenA = await TokenAsync(TeamRole.Admin, TenantA);
        var own = await CreateOkAsync(tokenA);

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{own.Id}/clinicians", tokenA, new ClinicianSetRequest(Database.UnitsOfB[0], [Guid.NewGuid()]));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM catalog.service_clinicians WHERE service_id = @id", ("id", own.Id)));
    }

    [Fact]
    public async Task Same_name_in_two_orgs_is_allowed()
    {
        var name = UniqueName("Shared");

        await CreateOkAsync(await TokenAsync(TeamRole.Admin, TenantA), NewRequest(name));
        await CreateOkAsync(await TokenAsync(TeamRole.Admin, TenantB), NewRequest(name));
    }

    [Fact]
    public async Task Lists_are_isolated_between_tenants()
    {
        var tokenA = await TokenAsync(TeamRole.Admin, TenantA);
        var tokenB = await TokenAsync(TeamRole.Admin, TenantB);
        var tag = Guid.NewGuid().ToString("N");
        var idsA = new List<Guid>();
        var idsB = new List<Guid>();
        for (var i = 0; i < 2; i++)
        {
            idsA.Add((await CreateOkAsync(tokenA, NewRequest($"Iso A {tag} {i}"))).Id);
            idsB.Add((await CreateOkAsync(tokenB, NewRequest($"Iso B {tag} {i}"))).Id);
        }

        var tokens = new Dictionary<Guid, string> { [TenantA] = tokenA, [TenantB] = tokenB };
        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant => (await ListAsync(tokens[tenant], "?includeInactive=true")).Where(s => s.Name.Contains(tag, StringComparison.Ordinal)).Select(s => s.Id).ToList(),
            TenantA,
            idsA,
            TenantB,
            idsB);
    }
}
