using System.Net;
using Clinical.Dentistry;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Dentistry;

/// <summary>Tenant A x B on every odontogram and catalog endpoint (D-89). B owns the data, A attacks.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class DentistryIsolationTests(ApiFixture api) : DentistryTestBase(api)
{
    [Fact]
    public async Task Clinician_of_another_org_gets_404_on_every_patient_route_and_changes_nothing()
    {
        var (victim, _) = await NewScopedSceneAsync(TenantB);
        var (attacker, _) = await NewScopedSceneAsync(TenantA);
        var entry = (await RecordOkAsync(victim, Condition(36, "caries", "O")))[0];
        var evolution = await EvolutionOkAsync(victim.Clinician.Token, victim);
        var token = attacker.Clinician.Token;

        var responses = new[]
        {
            await GetAsync(token, OdontogramUrl(victim)),
            await GetAsync(token, OdontogramUrl(victim, "/teeth/36/history")),
            await PostJsonAsync(token, OdontogramUrl(victim, "/entries"), Batch(evolution.Id, Condition(36, "caries", "O"))),
            await PostJsonAsync(token, OdontogramUrl(victim, $"/entries/{entry.Id}/void"), new { reason = "attack" }),
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM dentistry.odontogram_entries WHERE patient_id = @p", ("p", victim.PatientId)));
    }

    [Fact]
    public async Task Clinician_of_another_org_gets_404_on_every_plan_route_and_changes_nothing()
    {
        var (victim, _) = await NewScopedSceneAsync(TenantB);
        var (attacker, _) = await NewScopedSceneAsync(TenantA);
        var procedure = await CreateProcedureOkAsync(victim.Admin);
        var plan = await ActivatedPlanAsync(victim, procedure.Id);
        var token = attacker.Clinician.Token;

        var responses = new[]
        {
            await GetAsync(token, PlansUrl(victim)),
            await GetAsync(token, PlansUrl(victim, $"/{plan.Plan.Id}")),
            await PostJsonAsync(token, PlansUrl(victim), new { basedOn = plan.Plan.Id }),
            await PutItemsAsync(token, victim, plan.Plan.Id, plan.Plan.Revision, PlanItem(procedure.Id, 36, 1)),
            await PostJsonAsync(token, PlansUrl(victim, $"/{plan.Plan.Id}/activate"), new { }),
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM dentistry.treatment_plans WHERE patient_id = @p", ("p", victim.PatientId)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM dentistry.treatment_plan_items WHERE plan_id = @p", ("p", plan.Plan.Id)));
    }

    [Fact]
    public async Task Plan_item_of_another_org_cannot_be_completed()
    {
        var (victim, _) = await NewScopedSceneAsync(TenantB);
        var (attacker, _) = await NewScopedSceneAsync(TenantA);
        var foreignProcedure = await CreateProcedureOkAsync(victim.Admin);
        var foreignPlan = await ActivatedPlanAsync(victim, foreignProcedure.Id);
        var ownProcedure = await CreateProcedureOkAsync(attacker.Admin);
        var evolution = await EvolutionOkAsync(attacker.Clinician.Token, attacker);

        var response = await PostJsonAsync(attacker.Clinician.Token, OdontogramUrl(attacker, "/entries"), Batch(evolution.Id, new { tooth = 36, kind = "procedure", procedureId = ownProcedure.Id, status = "done", planItemId = foreignPlan.Items[0].Id }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("pending", await ScalarAsync<string>("SELECT status FROM dentistry.treatment_plan_items WHERE id = @i", ("i", foreignPlan.Items[0].Id)));
    }

    [Fact]
    public async Task Each_org_reads_only_its_own_catalog_with_the_shared_assertion()
    {
        var sceneA = await NewSceneAsync(TenantA);
        var sceneB = await NewSceneAsync(TenantB);
        var a = await CreateProcedureOkAsync(sceneA.Admin);
        var b = await CreateProcedureOkAsync(sceneB.Admin);

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant =>
            {
                var scene = tenant == TenantA ? sceneA : sceneB;
                var all = await ReadAsync<List<ProcedureResponse>>(await GetAsync(scene.Admin.Token, "/api/dentistry/procedures?includeInactive=true"));
                var mine = all.Where(p => p.Id == a.Id || p.Id == b.Id).Select(p => p.Id).ToList();
                return mine;
            },
            TenantA,
            [a.Id],
            TenantB,
            [b.Id]);
    }

    [Fact]
    public async Task Admin_of_another_org_gets_404_when_editing_a_procedure_and_it_stays_unchanged()
    {
        var victim = await NewSceneAsync(TenantB);
        var attacker = await NewSceneAsync(TenantA);
        var procedure = await CreateProcedureOkAsync(victim.Admin, price: 99m);

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/dentistry/procedures/{procedure.Id}", attacker.Admin.Token, new { name = "hacked", defaultPrice = 1m, active = false });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(99m, await ScalarAsync<decimal>("SELECT default_price FROM dentistry.procedures WHERE id = @i", ("i", procedure.Id)));
    }

    [Fact]
    public async Task Procedure_of_another_org_cannot_be_used_in_a_batch()
    {
        var (victim, _) = await NewScopedSceneAsync(TenantB);
        var (attacker, _) = await NewScopedSceneAsync(TenantA);
        var foreign = await CreateProcedureOkAsync(victim.Admin);
        var evolution = await EvolutionOkAsync(attacker.Clinician.Token, attacker);

        var response = await PostJsonAsync(attacker.Clinician.Token, OdontogramUrl(attacker, "/entries"), Batch(evolution.Id, new { tooth = 36, kind = "procedure", procedureId = foreign.Id, status = "done" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
