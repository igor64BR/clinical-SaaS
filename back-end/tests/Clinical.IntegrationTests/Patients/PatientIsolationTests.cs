using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Registry;

namespace Clinical.IntegrationTests.Patients;

/// <summary>Tenant A x B on every patients endpoint (D-89).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class PatientIsolationTests(ApiFixture api) : PatientsTestBase(api)
{
    private async Task<(string TokenA, PatientResponse OfB, PatientResponse AdultOfB)> ArrangeAsync()
    {
        var tokenB = await TokenAsync(TeamRole.Admin, TenantB);
        var adultB = await CreateOkAsync(tokenB, AdultRequest("Isolated Adult"));
        var minorB = await CreateOkAsync(tokenB, MinorRequest(adultB.Id, "Isolated Minor"));
        return (await TokenAsync(TeamRole.Admin, TenantA), minorB, adultB);
    }

    [Fact]
    public async Task Get_by_id_of_another_org_answers_404()
    {
        var (token, foreign, _) = await ArrangeAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, $"/api/patients/{foreign.Id}", token)).StatusCode);
    }

    [Fact]
    public async Task Put_of_another_org_answers_404_and_changes_nothing()
    {
        var (token, foreign, _) = await ArrangeAsync();
        var update = new PatientUpdateRequest("Hacked", null, foreign.BirthDate, null, NewMobile(), null);

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/patients/{foreign.Id}", token, update);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Isolated Minor", await ScalarAsync<string>("SELECT full_name FROM patients.patients WHERE id = @id", ("id", foreign.Id)));
    }

    [Fact]
    public async Task Document_change_of_another_org_answers_404()
    {
        var (token, foreign, _) = await ArrangeAsync();

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/patients/{foreign.Id}/document", token, new DocumentChangeRequest(NewCpf()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Guardian_endpoints_of_another_org_answer_404()
    {
        var (token, foreign, guardian) = await ArrangeAsync();
        var own = await CreateOkAsync(token, AdultRequest());

        var add = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{foreign.Id}/guardians", token, new GuardianRequest(own.Id));
        var remove = await Client.SendAsync(HttpMethod.Delete, $"/api/patients/{foreign.Id}/guardians/{guardian.Id}", token);
        var verify = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{foreign.Id}/guardians/{guardian.Id}/verify", token);

        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, remove.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, verify.StatusCode);
        Assert.Equal("pending_document", await ScalarAsync<string>("SELECT status FROM patients.guardianships WHERE patient_id = @id", ("id", foreign.Id)));
    }

    [Fact]
    public async Task Search_by_cpf_and_mobile_of_another_org_finds_nothing_and_post_does_not_collide()
    {
        var (token, _, adultB) = await ArrangeAsync();

        var byCpf = await SearchAsync(token, adultB.Cpf);
        var byMobile = await SearchAsync(token, adultB.Mobile);
        var sameCpf = await Client.SendAsync(HttpMethod.Post, "/api/patients", token, AdultRequest(cpf: adultB.Cpf));

        Assert.Empty(byCpf.Items);
        Assert.Empty(byMobile.Items);
        Assert.Equal(HttpStatusCode.Created, sameCpf.StatusCode);
    }

    [Fact]
    public async Task Patient_lists_are_isolated_between_tenants()
    {
        var tokenA = await TokenAsync(TeamRole.Admin, TenantA);
        var tokenB = await TokenAsync(TeamRole.Admin, TenantB);
        var idsA = new List<Guid>();
        var idsB = new List<Guid>();
        for (var i = 0; i < 2; i++)
        {
            idsA.Add((await CreateOkAsync(tokenA, AdultRequest($"Listiso Alpha {i}"))).Id);
            idsB.Add((await CreateOkAsync(tokenB, AdultRequest($"Listiso Beta {i}"))).Id);
        }

        var tokens = new Dictionary<Guid, string> { [TenantA] = tokenA, [TenantB] = tokenB };
        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant =>
            {
                var page = await SearchAsync(tokens[tenant], "listiso");
                return page.Items.Select(item => item.Id).ToList();
            },
            TenantA,
            idsA,
            TenantB,
            idsB);
    }
}
