using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Dentistry;

/// <summary>Every clinical read and write of the odontogram lands on the clinical access trail (opaque patient, no content).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class DentistryAuditTests(ApiFixture api) : DentistryTestBase(api)
{
    private Task<long> EventsAsync(Guid user, string action) =>
        ScalarAsync<long>("SELECT count(*) FROM audit.clinical_access_events WHERE user_id = @u AND action = @a AND resource = 'odontogram'", ("u", user), ("a", action));

    [Fact]
    public async Task Read_history_create_and_void_each_write_an_event()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var user = scene.Clinician.UserId;

        var entry = (await RecordOkAsync(scene, Condition(36, "caries", "O")))[0];
        Assert.Equal(1L, await EventsAsync(user, "create"));

        await OdontogramOkAsync(scene.Clinician.Token, scene);
        (await GetAsync(scene.Clinician.Token, OdontogramUrl(scene, "/teeth/36/history"))).EnsureSuccessStatusCode();
        Assert.Equal(2L, await EventsAsync(user, "read"));

        (await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, $"/entries/{entry.Id}/void"), new { reason = "Wrong" })).EnsureSuccessStatusCode();
        Assert.Equal(1L, await EventsAsync(user, "write"));
    }

    [Fact]
    public async Task Rejected_batch_writes_no_create_event_and_no_content_in_the_trail()
    {
        var (scene, _) = await NewScopedSceneAsync();

        await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, "/entries"), Batch(Guid.NewGuid(), Condition(19, "caries", "O")));

        Assert.Equal(0L, await EventsAsync(scene.Clinician.UserId, "create"));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM audit.clinical_access_events WHERE user_id = @u AND resource ILIKE '%caries%'", ("u", scene.Clinician.UserId)));
    }

    private Task<long> PlanEventsAsync(Guid user, string action) =>
        ScalarAsync<long>("SELECT count(*) FROM audit.clinical_access_events WHERE user_id = @u AND action = @a AND resource = 'treatment-plan'", ("u", user), ("a", action));

    [Fact]
    public async Task Plan_create_replace_activate_and_read_each_write_an_event()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var user = scene.Clinician.UserId;

        var draft = await CreatePlanOkAsync(scene.Clinician.Token, scene);
        Assert.Equal(1L, await PlanEventsAsync(user, "create"));

        (await PutItemsAsync(scene.Clinician.Token, scene, draft.Plan.Id, draft.Plan.Revision, PlanItem(procedure.Id, 36, 1))).EnsureSuccessStatusCode();
        (await PostJsonAsync(scene.Clinician.Token, PlansUrl(scene, $"/{draft.Plan.Id}/activate"), new { })).EnsureSuccessStatusCode();
        Assert.Equal(2L, await PlanEventsAsync(user, "write"));

        (await GetAsync(scene.Clinician.Token, PlansUrl(scene))).EnsureSuccessStatusCode();
        (await GetAsync(scene.Clinician.Token, PlansUrl(scene, $"/{draft.Plan.Id}"))).EnsureSuccessStatusCode();
        Assert.Equal(2L, await PlanEventsAsync(user, "read"));
    }
}
