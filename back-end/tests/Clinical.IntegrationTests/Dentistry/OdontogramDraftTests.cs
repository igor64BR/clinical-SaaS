using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Clinical.Dentistry;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Dentistry;

/// <summary>Server-side draft of the pending marks (change add-odontogram-void-and-draft).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class OdontogramDraftTests(ApiFixture api) : DentistryTestBase(api)
{
    private static string DraftUrl(Scene scene) => OdontogramUrl(scene, "/draft");

    private async Task<HttpResponseMessage> PutDraftAsync(string token, Scene scene, int? ifMatch, params object[] items)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, DraftUrl(scene)) { Content = JsonContent.Create(new { items }) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (ifMatch is { } version)
        {
            request.Headers.TryAddWithoutValidation("If-Match", $"\"{version}\"");
        }

        return await Client.SendAsync(request, Ct);
    }

    private Task<HttpResponseMessage> DeleteDraftAsync(string token, Scene scene) => Client.SendAsync(HttpMethod.Delete, DraftUrl(scene), token);

    private Task<long> RowsAsync(Scene scene) =>
        ScalarAsync<long>("SELECT count(*) FROM dentistry.odontogram_drafts WHERE patient_id = @p", ("p", scene.PatientId));

    private Task<long> EventsAsync(Guid user, string action) =>
        ScalarAsync<long>("SELECT count(*) FROM audit.clinical_access_events WHERE user_id = @u AND action = @a AND resource = 'odontogram-draft'", ("u", user), ("a", action));

    [Fact]
    public async Task Create_update_read_and_delete_walk_the_versions_and_the_audit_trail()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var token = scene.Clinician.Token;
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(token, DraftUrl(scene))).StatusCode);
        Assert.Equal(0L, await EventsAsync(scene.Clinician.UserId, "read"));

        var created = await ReadAsync<DraftResponse>(await PutDraftAsync(token, scene, null, Condition(36, "caries", "O")));
        Assert.Equal(1, created.Version);
        var updated = await ReadAsync<DraftResponse>(await PutDraftAsync(token, scene, 1, Condition(36, "caries", "O"), Condition(37, "caries", "M")));
        Assert.Equal(2, updated.Version);

        var read = await ReadAsync<DraftResponse>(await GetAsync(token, DraftUrl(scene)));
        Assert.Equal(2, read.Version);
        Assert.Equal(2, read.Items.Count);
        Assert.Equal(36, read.Items[0].Tooth);
        Assert.Equal(1L, await EventsAsync(scene.Clinician.UserId, "read"));
        Assert.Equal(2L, await EventsAsync(scene.Clinician.UserId, "write"));

        Assert.Equal(HttpStatusCode.NoContent, (await DeleteDraftAsync(token, scene)).StatusCode);
        Assert.Equal(0L, await RowsAsync(scene));
        Assert.Equal(1L, await EventsAsync(scene.Clinician.UserId, "delete"));
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(token, DraftUrl(scene))).StatusCode);
        Assert.Equal(1L, await EventsAsync(scene.Clinician.UserId, "read"));
    }

    [Fact]
    public async Task Empty_list_deletes_the_draft()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await PutDraftAsync(scene.Clinician.Token, scene, null, Condition(36, "caries", "O"));

        var response = await PutDraftAsync(scene.Clinician.Token, scene, 1);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0L, await RowsAsync(scene));
    }

    [Fact]
    public async Task Stale_or_missing_if_match_on_an_existing_draft_is_412_with_the_current_version()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var token = scene.Clinician.Token;
        await PutDraftAsync(token, scene, null, Condition(36, "caries", "O"));
        await PutDraftAsync(token, scene, 1, Condition(36, "caries", "O"), Condition(37, "caries", "M"));

        var stale = await PutDraftAsync(token, scene, 1, Condition(11, "caries", "V"));
        var absent = await PutDraftAsync(token, scene, null, Condition(11, "caries", "V"));

        foreach (var response in new[] { stale, absent })
        {
            Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(Ct);
            Assert.Equal(2, body.GetProperty("currentVersion").GetInt32());
        }

        Assert.Equal(2, (await ReadAsync<DraftResponse>(await GetAsync(token, DraftUrl(scene)))).Items.Count);
    }

    [Fact]
    public async Task Invalid_items_are_400_without_requiring_an_evolution_and_store_nothing()
    {
        var (scene, _) = await NewScopedSceneAsync();

        var badTooth = await PutDraftAsync(scene.Clinician.Token, scene, null, Condition(19, "caries", "O"));
        var badFace = await PutDraftAsync(scene.Clinician.Token, scene, null, Condition(36, "caries", "X"));
        var badCode = await PutDraftAsync(scene.Clinician.Token, scene, null, Condition(36, "nope", "O"));
        var tooMany = await PutDraftAsync(scene.Clinician.Token, scene, null, [.. Enumerable.Repeat(Condition(36, "caries", "O"), 101)]);

        Assert.All(new[] { badTooth, badFace, badCode, tooMany }, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        Assert.Equal(0L, await RowsAsync(scene));
    }

    [Fact]
    public async Task Another_clinician_of_the_unit_never_sees_the_draft_and_keeps_their_own()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var other = await ActorAsync(TeamRole.Clinician, scene.Tenant);
        await PutDraftAsync(scene.Clinician.Token, scene, null, Condition(36, "caries", "O"));

        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(other.Token, DraftUrl(scene))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await DeleteDraftAsync(other.Token, scene)).StatusCode);
        var theirs = await ReadAsync<DraftResponse>(await PutDraftAsync(other.Token, scene, null, Condition(11, "caries", "V")));

        Assert.Equal(1, theirs.Version);
        Assert.Equal(2L, await RowsAsync(scene));
        Assert.Single((await ReadAsync<DraftResponse>(await GetAsync(scene.Clinician.Token, DraftUrl(scene)))).Items);
    }

    [Fact]
    public async Task Secretary_is_403_on_every_route_and_each_denial_is_audited()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await PutDraftAsync(scene.Clinician.Token, scene, null, Condition(36, "caries", "O"));
        var token = scene.Secretary.Token;

        var responses = new[]
        {
            await GetAsync(token, DraftUrl(scene)),
            await PutDraftAsync(token, scene, null, Condition(36, "caries", "O")),
            await DeleteDraftAsync(token, scene),
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
        Assert.Equal(3L, await ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u AND resource = 'odontogram-draft' AND patient_id = @p", ("u", scene.Secretary.UserId), ("p", scene.PatientId)));
        Assert.Equal(1L, await RowsAsync(scene));
    }

    [Fact]
    public async Task Clinician_of_another_org_gets_404_on_every_route_and_changes_nothing()
    {
        var (victim, _) = await NewScopedSceneAsync(TenantB);
        var (attacker, _) = await NewScopedSceneAsync(TenantA);
        await PutDraftAsync(victim.Clinician.Token, victim, null, Condition(36, "caries", "O"));
        var token = attacker.Clinician.Token;

        var responses = new[]
        {
            await GetAsync(token, DraftUrl(victim)),
            await PutDraftAsync(token, victim, null, Condition(11, "caries", "V")),
            await DeleteDraftAsync(token, victim),
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(1L, await RowsAsync(victim));
        Assert.Equal(1, (await ReadAsync<DraftResponse>(await GetAsync(victim.Clinician.Token, DraftUrl(victim)))).Version);
    }

    [Fact]
    public async Task Expired_draft_is_404_and_deleted_on_read_without_a_read_event()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await PutDraftAsync(scene.Clinician.Token, scene, null, Condition(36, "caries", "O"));
        await ScalarAsync<long>("WITH u AS (UPDATE dentistry.odontogram_drafts SET expires_at = now() - interval '1 minute' WHERE patient_id = @p RETURNING 1) SELECT count(*) FROM u", ("p", scene.PatientId));

        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(scene.Clinician.Token, DraftUrl(scene))).StatusCode);

        Assert.Equal(0L, await RowsAsync(scene));
        Assert.Equal(0L, await EventsAsync(scene.Clinician.UserId, "read"));
    }

    [Fact]
    public async Task Saving_sets_the_expiry_seven_days_ahead_and_sweeps_expired_drafts_of_the_tenant()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var (stale, _) = await NewScopedSceneAsync();
        await PutDraftAsync(stale.Clinician.Token, stale, null, Condition(36, "caries", "O"));
        await ScalarAsync<long>("WITH u AS (UPDATE dentistry.odontogram_drafts SET expires_at = now() - interval '1 minute' WHERE patient_id = @p RETURNING 1) SELECT count(*) FROM u", ("p", stale.PatientId));

        await PutDraftAsync(scene.Clinician.Token, scene, null, Condition(36, "caries", "O"));

        Assert.Equal(0L, await RowsAsync(stale));
        var days = await ScalarAsync<double>("SELECT (extract(epoch FROM expires_at - updated_at) / 86400)::float8 FROM dentistry.odontogram_drafts WHERE patient_id = @p", ("p", scene.PatientId));
        Assert.Equal(7d, days, 3);
    }

    [Fact]
    public async Task Recording_the_batch_deletes_only_the_author_draft_of_that_patient()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var other = await ActorAsync(TeamRole.Clinician, scene.Tenant);
        await PutDraftAsync(scene.Clinician.Token, scene, null, Condition(36, "caries", "O"));
        await PutDraftAsync(other.Token, scene, null, Condition(11, "caries", "V"));

        await RecordOkAsync(scene, Condition(36, "caries", "O"));

        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(scene.Clinician.Token, DraftUrl(scene))).StatusCode);
        Assert.Equal(1L, await RowsAsync(scene));
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(other.Token, DraftUrl(scene))).StatusCode);
    }

    [Fact]
    public async Task Rejected_batch_keeps_the_draft()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await PutDraftAsync(scene.Clinician.Token, scene, null, Condition(36, "caries", "O"));

        var response = await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, "/entries"), Batch(Guid.NewGuid(), Condition(19, "caries", "O")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(1L, await RowsAsync(scene));
    }
}
