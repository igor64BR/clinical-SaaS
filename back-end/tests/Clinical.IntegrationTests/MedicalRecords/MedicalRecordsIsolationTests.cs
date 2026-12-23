using System.Net;
using Clinical.IntegrationTests.Support;
using Clinical.MedicalRecords;

namespace Clinical.IntegrationTests.MedicalRecords;

/// <summary>Tenant A x B on every medical record endpoint (D-89). B owns the data, A attacks.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class MedicalRecordsIsolationTests(ApiFixture api) : MedicalRecordsTestBase(api)
{
    [Fact]
    public async Task Clinician_of_another_org_gets_404_on_every_route_and_changes_nothing()
    {
        var (victim, _) = await NewScopedSceneAsync(TenantB);
        var (attacker, _) = await NewScopedSceneAsync(TenantA);
        await AnamnesisOkAsync(victim.Clinician.Token, victim);
        var evolution = await EvolutionOkAsync(victim.Clinician.Token, victim);
        var token = attacker.Clinician.Token;

        var responses = new[]
        {
            await GetAsync(token, Url(victim)),
            await GetAsync(token, Url(victim, "/anamnesis/versions")),
            await GetAsync(token, Url(victim, "/evolutions")),
            await GetAsync(token, Url(victim, $"/evolutions/{evolution.Id}")),
            await PostJsonAsync(token, Url(victim, "/anamnesis"), new { answers = ValidAnswers }),
            await PostJsonAsync(token, Url(victim, "/evolutions"), new { text = "attack" }),
            await PostJsonAsync(token, Url(victim, $"/evolutions/{evolution.Id}/addenda"), new { reason = "r", text = "attack" }),
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM medical_records.anamnesis_versions v JOIN medical_records.medical_records r ON r.id = v.medical_record_id WHERE r.patient_id = @p", ("p", victim.PatientId)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM medical_records.evolutions e JOIN medical_records.medical_records r ON r.id = e.medical_record_id WHERE r.patient_id = @p", ("p", victim.PatientId)));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM medical_records.addenda WHERE evolution_id = @e", ("e", evolution.Id)));
    }

    [Fact]
    public async Task Each_org_reads_only_its_own_evolutions_with_the_shared_assertion()
    {
        var (sceneA, _) = await NewScopedSceneAsync(TenantA);
        var (sceneB, _) = await NewScopedSceneAsync(TenantB);
        var idsOfA = new[] { (await EvolutionOkAsync(sceneA.Clinician.Token, sceneA)).Id };
        var idsOfB = new[] { (await EvolutionOkAsync(sceneB.Clinician.Token, sceneB)).Id };
        var scenes = new Dictionary<Guid, Clinical.IntegrationTests.Scheduling.Scene> { [TenantA] = sceneA, [TenantB] = sceneB };

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant =>
            {
                var scene = scenes[tenant];
                var record = await ReadAsync<MedicalRecordResponse>(await GetAsync(scene.Clinician.Token, Url(scene)));
                return record.Evolutions.Items.Select(e => e.Id).ToList();
            },
            TenantA,
            idsOfA,
            TenantB,
            idsOfB);
    }
}
