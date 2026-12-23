using System.Net;
using Clinical.Dentistry;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Dentistry;

[Collection(ApiTestGroup.Name)]
public sealed class TreatmentPlanTests(ApiFixture api) : DentistryTestBase(api)
{
    private static readonly string[] Occlusal = ["O"];
    private static readonly string[] InvalidFields = ["items[0].tooth", "items[1].procedureId", "items[2].stage", "items[2].quantity"];

    [Fact]
    public async Task Author_builds_three_items_in_two_stages_and_activates_with_the_total()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var restoration = await CreateProcedureOkAsync(scene.Admin, price: 150m);
        var cleaning = await CreateProcedureOkAsync(scene.Admin, price: 100m);
        var draft = await CreatePlanOkAsync(scene.Clinician.Token, scene);

        var filled = await ReadAsync<PlanResponse>(await PutItemsAsync(
            scene.Clinician.Token,
            scene,
            draft.Plan.Id,
            draft.Plan.Revision,
            PlanItem(cleaning.Id, null, 2),
            PlanItem(restoration.Id, 36, 1, Occlusal, quantity: 2),
            PlanItem(restoration.Id, 46, 1, unitPrice: 120m)));
        var active = await ReadAsync<PlanResponse>(await PostJsonAsync(scene.Clinician.Token, PlansUrl(scene, $"/{draft.Plan.Id}/activate"), new { }));

        Assert.Equal((1, "draft", 1), (draft.Plan.Version, draft.Plan.Status, filled.Plan.Revision));
        Assert.Equal([1, 1, 2], filled.Items.Select(i => i.Stage));
        Assert.Equal([1, 2, 3], filled.Items.Select(i => i.Position));
        Assert.Equal([150m, 120m, 100m], filled.Items.Select(i => i.UnitPrice));
        Assert.Equal(2 * 150m + 120m + 100m, active.Plan.Total);
        Assert.Equal(("active", 3), (active.Plan.Status, active.Plan.ItemCount));
        Assert.All(active.Items, i => Assert.Equal("pending", i.Status));
    }

    [Fact]
    public async Task Draft_of_another_clinician_cannot_be_changed_or_activated_and_the_denial_is_audited()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var colleague = await ActorAsync(TeamRole.Clinician);
        var draft = await CreatePlanOkAsync(scene.Clinician.Token, scene);

        var put = await PutItemsAsync(colleague.Token, scene, draft.Plan.Id, 0, PlanItem(procedure.Id, 36, 1));
        var activate = await PostJsonAsync(colleague.Token, PlansUrl(scene, $"/{draft.Plan.Id}/activate"), new { });

        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, activate.StatusCode);
        Assert.Equal(2L, await DeniedCountAsync(colleague.UserId));
        Assert.Equal(2L, await ClinicalEventsAsync(colleague.UserId, "denied", scene.PatientId));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM dentistry.treatment_plan_items WHERE plan_id = @p", ("p", draft.Plan.Id)));
    }

    [Fact]
    public async Task Another_clinician_creates_a_new_version_from_the_active_one_and_the_old_one_stays_readable()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var colleague = await ActorAsync(TeamRole.Clinician);
        var v1 = await ActivatedPlanAsync(scene, procedure.Id);

        var draft = await CreatePlanOkAsync(colleague.Token, scene, v1.Plan.Id);
        var v2 = await ReadAsync<PlanResponse>(await PostJsonAsync(colleague.Token, PlansUrl(scene, $"/{draft.Plan.Id}/activate"), new { }));
        var old = await ReadAsync<PlanResponse>(await GetAsync(colleague.Token, PlansUrl(scene, $"/{v1.Plan.Id}")));
        var versions = await ReadAsync<List<PlanSummaryResponse>>(await GetAsync(colleague.Token, PlansUrl(scene)));

        Assert.Equal((2, "active", v1.Plan.Id, colleague.UserId), (v2.Plan.Version, v2.Plan.Status, v2.Plan.BasedOnId, v2.Plan.AuthorUserId));
        Assert.Equal(v1.Items.Select(i => (i.ProcedureId, i.Tooth, i.UnitPrice)), v2.Items.Select(i => (i.ProcedureId, i.Tooth, i.UnitPrice)));
        Assert.Equal("superseded", old.Plan.Status);
        Assert.Single(old.Items);
        Assert.Equal([2, 1], versions.Select(v => v.Version));
        Assert.Equal(["active", "superseded"], versions.Select(v => v.Status));
    }

    [Fact]
    public async Task Second_draft_is_a_409_and_based_on_another_patients_plan_is_a_404()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var (other, _) = await NewScopedSceneAsync();
        var otherProcedure = await CreateProcedureOkAsync(other.Admin);
        var otherPlan = await ActivatedPlanAsync(other, otherProcedure.Id);
        await CreatePlanOkAsync(scene.Clinician.Token, scene);

        var second = await PostJsonAsync(scene.Clinician.Token, PlansUrl(scene), new { });
        var foreign = await PostJsonAsync(scene.Clinician.Token, PlansUrl(scene), new { basedOn = otherPlan.Plan.Id });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
    }

    [Fact]
    public async Task Stale_or_missing_if_match_is_rejected_and_changes_nothing()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var draft = await CreatePlanOkAsync(scene.Clinician.Token, scene);
        (await PutItemsAsync(scene.Clinician.Token, scene, draft.Plan.Id, draft.Plan.Revision, PlanItem(procedure.Id, 36, 1))).EnsureSuccessStatusCode();

        var stale = await PutItemsAsync(scene.Clinician.Token, scene, draft.Plan.Id, draft.Plan.Revision, PlanItem(procedure.Id, 46, 1), PlanItem(procedure.Id, 47, 1));
        var missing = await PutItemsAsync(scene.Clinician.Token, scene, draft.Plan.Id, null, PlanItem(procedure.Id, 46, 1));

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal((HttpStatusCode)428, missing.StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM dentistry.treatment_plan_items WHERE plan_id = @p", ("p", draft.Plan.Id)));
    }

    [Fact]
    public async Task Active_plan_cannot_change_and_an_empty_draft_cannot_be_activated()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var active = await ActivatedPlanAsync(scene, procedure.Id);
        var empty = await CreatePlanOkAsync(scene.Clinician.Token, scene);

        var change = await PutItemsAsync(scene.Clinician.Token, scene, active.Plan.Id, active.Plan.Revision, PlanItem(procedure.Id, 36, 1));
        var activateEmpty = await PostJsonAsync(scene.Clinician.Token, PlansUrl(scene, $"/{empty.Plan.Id}/activate"), new { });
        var activateAgain = await PostJsonAsync(scene.Clinician.Token, PlansUrl(scene, $"/{active.Plan.Id}/activate"), new { });

        Assert.Equal(HttpStatusCode.Conflict, change.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, activateEmpty.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, activateAgain.StatusCode);
    }

    [Fact]
    public async Task Invalid_items_are_a_400_with_the_field()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var draft = await CreatePlanOkAsync(scene.Clinician.Token, scene);

        var response = await PutItemsAsync(scene.Clinician.Token, scene, draft.Plan.Id, draft.Plan.Revision, PlanItem(procedure.Id, 19, 1), PlanItem(Guid.NewGuid(), 36, 1), PlanItem(procedure.Id, 36, 0, quantity: 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.All(InvalidFields, field => Assert.Contains(field, body, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Done_entry_marks_the_plan_item_done_and_planned_marks_come_from_the_active_plan()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var plan = await ActivatedPlanAsync(scene, procedure.Id, 46);
        var itemId = plan.Items[0].Id;

        var before = await OdontogramOkAsync(scene.Clinician.Token, scene);
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);
        var response = await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, "/entries"), Batch(evolution.Id, new { tooth = 46, faces = Occlusal, kind = "procedure", procedureId = procedure.Id, status = "done", planItemId = itemId }));
        var entry = Assert.Single(await ReadAsync<List<EntryResponse>>(response, HttpStatusCode.Created));
        var after = await OdontogramOkAsync(scene.Clinician.Token, scene);
        var reloaded = await ReadAsync<PlanResponse>(await GetAsync(scene.Clinician.Token, PlansUrl(scene, $"/{plan.Plan.Id}")));
        var again = await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, "/entries"), Batch(evolution.Id, new { tooth = 46, faces = Occlusal, kind = "procedure", procedureId = procedure.Id, status = "done", planItemId = itemId }));

        var planned = Assert.Single(before.Planned);
        Assert.Equal((itemId, 46, procedure.Code), (planned.PlanItemId, planned.Tooth, planned.Code));
        Assert.Empty(before.Teeth);
        Assert.Empty(after.Planned);
        Assert.Equal(("done", "done"), (after.Teeth.Single().Marks.Single().Status, reloaded.Items[0].Status));
        Assert.Equal(itemId, entry.PlanItemId);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task Planned_marks_follow_the_dentition_and_are_not_shown_in_a_past_view()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        await ActivatedPlanAsync(scene, procedure.Id, 55);

        var permanent = await OdontogramOkAsync(scene.Clinician.Token, scene);
        var deciduous = await OdontogramOkAsync(scene.Clinician.Token, scene, "?dentition=deciduous");
        var past = await OdontogramOkAsync(scene.Clinician.Token, scene, $"?dentition=deciduous&at={DateTime.UtcNow:yyyy-MM-dd}");

        Assert.Empty(permanent.Planned);
        Assert.Equal([55], deciduous.Planned.Select(p => p.Tooth));
        Assert.Empty(past.Planned);
    }

    [Fact]
    public async Task Plan_item_of_the_wrong_procedure_tooth_or_a_superseded_plan_is_rejected_and_void_reopens_the_item()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var other = await CreateProcedureOkAsync(scene.Admin);
        var plan = await ActivatedPlanAsync(scene, procedure.Id, 36);
        var itemId = plan.Items[0].Id;
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);
        var url = OdontogramUrl(scene, "/entries");

        var wrongProcedure = await PostJsonAsync(scene.Clinician.Token, url, Batch(evolution.Id, new { tooth = 36, kind = "procedure", procedureId = other.Id, status = "done", planItemId = itemId }));
        var wrongTooth = await PostJsonAsync(scene.Clinician.Token, url, Batch(evolution.Id, new { tooth = 37, kind = "procedure", procedureId = procedure.Id, status = "done", planItemId = itemId }));
        var onCondition = await PostJsonAsync(scene.Clinician.Token, url, Batch(evolution.Id, new { tooth = 36, kind = "condition", code = "caries", planItemId = itemId }));
        var done = (await ReadAsync<List<EntryResponse>>(await PostJsonAsync(scene.Clinician.Token, url, Batch(evolution.Id, new { tooth = 36, kind = "procedure", procedureId = procedure.Id, status = "done", planItemId = itemId })), HttpStatusCode.Created))[0];
        (await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, $"/entries/{done.Id}/void"), new { reason = "Not done" })).EnsureSuccessStatusCode();
        var reopened = await ReadAsync<PlanResponse>(await GetAsync(scene.Clinician.Token, PlansUrl(scene, $"/{plan.Plan.Id}")));

        Assert.Equal(HttpStatusCode.BadRequest, wrongProcedure.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, wrongTooth.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, onCondition.StatusCode);
        Assert.Equal("pending", reopened.Items[0].Status);
        Assert.Single((await OdontogramOkAsync(scene.Clinician.Token, scene)).Planned);
    }

    [Fact]
    public async Task Deactivated_procedure_keeps_old_plan_lines_readable()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var plan = await ActivatedPlanAsync(scene, procedure.Id);
        (await Client.SendAsync(HttpMethod.Put, $"/api/dentistry/procedures/{procedure.Id}", scene.Admin.Token, new { name = procedure.Name, defaultPrice = procedure.DefaultPrice, active = false })).EnsureSuccessStatusCode();

        var reloaded = await ReadAsync<PlanResponse>(await GetAsync(scene.Clinician.Token, PlansUrl(scene, $"/{plan.Plan.Id}")));

        Assert.Equal(procedure.Code, reloaded.Items[0].ProcedureCode);
    }

    [Fact]
    public async Task Unknown_plan_is_a_404()
    {
        var (scene, _) = await NewScopedSceneAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(scene.Clinician.Token, PlansUrl(scene, $"/{Guid.NewGuid()}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostJsonAsync(scene.Clinician.Token, PlansUrl(scene, $"/{Guid.NewGuid()}/activate"), new { })).StatusCode);
    }
}
