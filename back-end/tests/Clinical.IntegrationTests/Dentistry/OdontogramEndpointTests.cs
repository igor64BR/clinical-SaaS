using System.Net;
using Clinical.Dentistry;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Dentistry;

[Collection(ApiTestGroup.Name)]
public sealed class OdontogramEndpointTests(ApiFixture api) : DentistryTestBase(api)
{
    private static readonly string[] OcclusalOnly = ["O"];

    [Fact]
    public async Task Caries_on_the_occlusal_face_is_recorded_and_shown()
    {
        var (scene, _) = await NewScopedSceneAsync();

        var created = await RecordOkAsync(scene, Condition(36, "caries", "O"));
        var odontogram = await OdontogramOkAsync(scene.Clinician.Token, scene);

        var mark = Assert.Single(Assert.Single(odontogram.Teeth).Marks);
        Assert.Equal(36, odontogram.Teeth[0].Tooth);
        Assert.Equal(("caries", "condition", null), (mark.Code, mark.Kind, mark.Status));
        Assert.Equal(["O"], mark.Faces);
        Assert.Equal(created[0].Id, mark.Id);
        Assert.Equal(scene.Clinician.UserId, mark.AuthorUserId);
        Assert.Equal("permanent", odontogram.Dentition);
    }

    [Fact]
    public async Task Deciduous_dentition_is_a_separate_view()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await RecordOkAsync(scene, Condition(55, "caries", "O"), Condition(16, "restoration", "O"));

        var deciduous = await OdontogramOkAsync(scene.Clinician.Token, scene, "?dentition=deciduous");
        var permanent = await OdontogramOkAsync(scene.Clinician.Token, scene);

        Assert.Equal([55], deciduous.Teeth.Select(t => t.Tooth));
        Assert.Equal([16], permanent.Teeth.Select(t => t.Tooth));
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsync(scene.Clinician.Token, OdontogramUrl(scene, "?dentition=mixed"))).StatusCode);
    }

    [Fact]
    public async Task State_at_a_past_moment_hides_later_entries()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var first = (await RecordOkAsync(scene, Condition(36, "caries", "O")))[0];
        await Task.Delay(20, Ct);
        await RecordOkAsync(scene, Condition(36, "restoration", "O"));

        var past = await OdontogramOkAsync(scene.Clinician.Token, scene, $"?at={Uri.EscapeDataString(first.RecordedAt.ToString("O", System.Globalization.CultureInfo.InvariantCulture))}");
        var now = await OdontogramOkAsync(scene.Clinician.Token, scene);
        var yesterday = await OdontogramOkAsync(scene.Clinician.Token, scene, $"?at={DateTime.UtcNow.AddDays(-1):yyyy-MM-dd}");
        var today = await OdontogramOkAsync(scene.Clinician.Token, scene, $"?at={DateTime.UtcNow:yyyy-MM-dd}");

        Assert.Equal(["caries"], past.Teeth.Single().Marks.Select(m => m.Code));
        Assert.Equal(["caries", "restoration"], now.Teeth.Single().Marks.Select(m => m.Code));
        Assert.Empty(yesterday.Teeth);
        Assert.Equal(2, today.Teeth.Single().Marks.Count);
        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsync(scene.Clinician.Token, OdontogramUrl(scene, "?at=yesterday"))).StatusCode);
    }

    [Theory]
    [InlineData(19, "caries", "O", "items[1].tooth")]
    [InlineData(36, "caries", "X", "items[1].faces")]
    [InlineData(36, "missing", "M", "items[1].faces")]
    [InlineData(36, "unicorn", "O", "items[1].code")]
    public async Task Invalid_item_is_a_400_with_the_field_and_nothing_is_saved(int tooth, string code, string face, string field)
    {
        var (scene, _) = await NewScopedSceneAsync();
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);

        var response = await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, "/entries"), Batch(evolution.Id, Condition(36, "restoration", "D"), Condition(tooth, code, face)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM dentistry.odontogram_entries WHERE patient_id = @p", ("p", scene.PatientId)));
    }

    [Fact]
    public async Task Evolution_of_another_clinician_or_patient_is_rejected_and_nothing_is_saved()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var colleague = await ActorAsync(Clinical.Identity.Contracts.TeamRole.Clinician);
        var colleagueEvolution = await EvolutionOkAsync(colleague.Token, scene);
        var (otherScene, _) = await NewScopedSceneAsync();
        var otherPatientEvolution = await EvolutionOkAsync(otherScene.Clinician.Token, otherScene);

        foreach (var evolutionId in new[] { colleagueEvolution.Id, otherPatientEvolution.Id, Guid.NewGuid() })
        {
            var response = await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, "/entries"), Batch(evolutionId, Condition(36, "caries", "O")));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("evolutionId", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        }

        var missing = await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, "/entries"), new { items = new[] { Condition(36, "caries", "O") } });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM dentistry.odontogram_entries WHERE patient_id = @p", ("p", scene.PatientId)));
    }

    [Fact]
    public async Task Done_procedure_copies_the_catalog_code_and_rejects_inactive_or_planned()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);
        var url = OdontogramUrl(scene, "/entries");

        var done = await PostJsonAsync(scene.Clinician.Token, url, Batch(evolution.Id, new { tooth = 36, faces = OcclusalOnly, kind = "procedure", procedureId = procedure.Id, status = "done" }));
        var planned = await PostJsonAsync(scene.Clinician.Token, url, Batch(evolution.Id, new { tooth = 36, faces = OcclusalOnly, kind = "procedure", procedureId = procedure.Id, status = "planned" }));
        (await Client.SendAsync(HttpMethod.Put, $"/api/dentistry/procedures/{procedure.Id}", scene.Admin.Token, new { name = procedure.Name, defaultPrice = procedure.DefaultPrice, active = false })).EnsureSuccessStatusCode();
        var inactive = await PostJsonAsync(scene.Clinician.Token, url, Batch(evolution.Id, new { tooth = 36, kind = "procedure", procedureId = procedure.Id, status = "done" }));

        var entry = Assert.Single(await ReadAsync<List<EntryResponse>>(done, HttpStatusCode.Created));
        Assert.Equal((procedure.Code, "done", procedure.Id), (entry.Code, entry.Status, entry.ProcedureId));
        Assert.Equal(HttpStatusCode.BadRequest, planned.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, inactive.StatusCode);
    }

    [Fact]
    public async Task Author_voids_an_entry_which_leaves_the_state_but_stays_in_the_history()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var entry = (await RecordOkAsync(scene, Condition(36, "caries", "O")))[0];

        var voided = await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, $"/entries/{entry.Id}/void"), new { reason = "Wrong tooth" });
        var state = await OdontogramOkAsync(scene.Clinician.Token, scene);
        var history = await ReadAsync<ToothHistoryResponse>(await GetAsync(scene.Clinician.Token, OdontogramUrl(scene, "/teeth/36/history")));

        var voidEntry = await ReadAsync<EntryResponse>(voided, HttpStatusCode.Created);
        Assert.Equal((entry.Id, "Wrong tooth"), (voidEntry.VoidsEntryId, voidEntry.VoidReason));
        Assert.Empty(state.Teeth);
        Assert.Equal([entry.Id, voidEntry.Id], history.Entries.Select(e => e.Id));
        Assert.Equal([true, false], history.Entries.Select(e => e.Voided));
        Assert.All(history.Entries, e => Assert.NotEqual("Unknown author", e.AuthorName));
    }

    [Fact]
    public async Task Void_by_another_clinician_is_forbidden_and_audited_and_a_second_void_conflicts()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var colleague = await ActorAsync(Clinical.Identity.Contracts.TeamRole.Clinician);
        var entry = (await RecordOkAsync(scene, Condition(36, "caries", "O")))[0];
        var url = OdontogramUrl(scene, $"/entries/{entry.Id}/void");

        var foreign = await PostJsonAsync(colleague.Token, url, new { reason = "Mine now" });
        var noReason = await PostJsonAsync(scene.Clinician.Token, url, new { reason = " " });
        var shortReason = await PostJsonAsync(scene.Clinician.Token, url, new { reason = "  erro  " });
        var first = await PostJsonAsync(scene.Clinician.Token, url, new { reason = "Wrong" });
        var second = await PostJsonAsync(scene.Clinician.Token, url, new { reason = "Again" });

        Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);
        Assert.Equal(1L, await DeniedCountAsync(colleague.UserId));
        Assert.Equal(1L, await ClinicalEventsAsync(colleague.UserId, "denied", scene.PatientId));
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, shortReason.StatusCode);
        Assert.Contains("reason", await shortReason.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, $"/entries/{Guid.NewGuid()}/void"), new { reason = "x" })).StatusCode);
    }

    [Fact]
    public async Task History_of_an_invalid_tooth_is_a_400()
    {
        var (scene, _) = await NewScopedSceneAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await GetAsync(scene.Clinician.Token, OdontogramUrl(scene, "/teeth/19/history"))).StatusCode);
    }

    [Fact]
    public async Task Legend_lists_the_fixed_codes_and_both_dentitions()
    {
        var (scene, _) = await NewScopedSceneAsync();

        var legend = await ReadAsync<LegendResponse>(await GetAsync(scene.Clinician.Token, "/api/dentistry/legend"));

        Assert.Equal(DentistryLegend.Conditions, legend.Conditions);
        Assert.Equal(32, legend.PermanentTeeth.Count);
        Assert.Equal(20, legend.DeciduousTeeth.Count);
        Assert.Equal(["M", "D", "O", "V", "L"], legend.Faces);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync(scene.Admin.Token, "/api/dentistry/legend")).StatusCode);
    }
}
