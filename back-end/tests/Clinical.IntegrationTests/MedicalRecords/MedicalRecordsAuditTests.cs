using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.MedicalRecords;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Clinical.IntegrationTests.MedicalRecords;

/// <summary>Every 403 under /api/medical-records writes one row with patient, resource, action, IP and user agent.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class MedicalRecordsAuditTests(ApiFixture api) : MedicalRecordsTestBase(api)
{
    private sealed record DeniedRow(Guid? PatientId, string? Resource, string? Action, string? ClientIp, string? UserAgent, string Permission);

    private async Task<HttpResponseMessage> SendFromAsync(
        HttpMethod method,
        string url,
        string token,
        string remoteIp,
        string? forwardedFor = null,
        string? userAgent = null,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add(ApiFixture.RemoteIpHeader, remoteIp);
        if (forwardedFor is not null)
        {
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        }

        if (userAgent is not null)
        {
            request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Client.SendAsync(request, Ct);
    }

    private async Task<List<DeniedRow>> RowsAsync(Guid user)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(
            "SELECT patient_id, resource, action, client_ip, user_agent, permission FROM audit.access_denied_events WHERE user_id = @u ORDER BY occurred_at",
            connection);
        command.Parameters.AddWithValue("u", user);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var rows = new List<DeniedRow>();
        while (await reader.ReadAsync(Ct))
        {
            rows.Add(new DeniedRow(
                reader.IsDBNull(0) ? null : reader.GetGuid(0),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetString(5)));
        }

        return rows;
    }

    [Fact]
    public async Task Secretary_read_denied_by_permission_writes_one_row_with_patient_and_ip()
    {
        var (scene, _) = await NewScopedSceneAsync();

        var response = await SendFromAsync(HttpMethod.Get, Url(scene), scene.Secretary.Token, "203.0.113.7", userAgent: "TestAgent/1.0");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var row = Assert.Single(await RowsAsync(scene.Secretary.UserId));
        Assert.Equal(new DeniedRow(scene.PatientId, "medical-record", "read", "203.0.113.7", "TestAgent/1.0", Permissions.MedicalRecordsRead), row);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Secretary")]
    public async Task Permission_denial_maps_the_action_of_each_route(string role)
    {
        var (scene, _) = await NewScopedSceneAsync();
        var actor = role == "Admin" ? scene.Admin : scene.Secretary;
        var evolutionId = Guid.NewGuid();

        foreach (var (method, suffix) in new[] { (HttpMethod.Get, "/evolutions"), (HttpMethod.Post, "/evolutions"), (HttpMethod.Post, $"/evolutions/{evolutionId}/addenda") })
        {
            var response = await Client.SendAsync(method, Url(scene, suffix), actor.Token, method == HttpMethod.Post ? new { text = "x", reason = "r" } : null);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        var rows = await RowsAsync(actor.UserId);
        Assert.Equal(["read", "write", "addendum"], rows.Select(r => r.Action));
        Assert.All(rows, r => Assert.Equal((scene.PatientId, "medical-record"), (r.PatientId, r.Resource)));
    }

    [Fact]
    public async Task Clinician_out_of_scope_writing_an_evolution_writes_one_row_with_write_action()
    {
        var scene = await NewSceneAsync();

        var response = await SendFromAsync(HttpMethod.Post, Url(scene, "/evolutions"), scene.Clinician.Token, "203.0.113.8", body: new { text = "x" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var row = Assert.Single(await RowsAsync(scene.Clinician.UserId));
        Assert.Equal((scene.PatientId, "medical-record", "write", "203.0.113.8", Permissions.MedicalRecordsWrite), (row.PatientId, row.Resource, row.Action, row.ClientIp, row.Permission));
        Assert.Equal(1L, await ClinicalEventsAsync(scene.Clinician.UserId, "denied", scene.PatientId));
    }

    [Fact]
    public async Task Addendum_by_a_non_author_writes_one_row_with_addendum_action()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);
        var colleague = await ActorAsync(TeamRole.Clinician);

        var response = await Client.SendAsync(HttpMethod.Post, Url(scene, $"/evolutions/{evolution.Id}/addenda"), colleague.Token, new { reason = "r", text = "t" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var row = Assert.Single(await RowsAsync(colleague.UserId));
        Assert.Equal((scene.PatientId, "addendum"), (row.PatientId, row.Action));
    }

    [Fact]
    public async Task Behind_a_trusted_proxy_the_forwarded_address_is_recorded()
    {
        var (scene, _) = await NewScopedSceneAsync();

        await SendFromAsync(HttpMethod.Get, Url(scene), scene.Secretary.Token, ApiFixture.TrustedProxy, forwardedFor: "198.51.100.9");

        Assert.Equal("198.51.100.9", Assert.Single(await RowsAsync(scene.Secretary.UserId)).ClientIp);
    }

    [Fact]
    public async Task Forwarded_header_from_an_untrusted_peer_is_ignored()
    {
        var (scene, _) = await NewScopedSceneAsync();

        await SendFromAsync(HttpMethod.Get, Url(scene), scene.Secretary.Token, "192.0.2.50", forwardedFor: "198.51.100.9");

        Assert.Equal("192.0.2.50", Assert.Single(await RowsAsync(scene.Secretary.UserId)).ClientIp);
    }

    [Fact]
    public async Task User_agent_is_truncated_to_256_characters()
    {
        var (scene, _) = await NewScopedSceneAsync();

        await SendFromAsync(HttpMethod.Get, Url(scene), scene.Secretary.Token, "203.0.113.7", userAgent: new string('a', 400));

        Assert.Equal(256, Assert.Single(await RowsAsync(scene.Secretary.UserId)).UserAgent!.Length);
    }

    [Fact]
    public async Task Route_without_clinical_metadata_leaves_the_clinical_columns_empty()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));
        var session = await Client.LoginOkAsync(email);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/units", session.AccessToken, new { name = "x" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var row = Assert.Single(await RowsAsync(Guid.Parse(session.Jwt().Claim("sub")!)));
        Assert.Equal((null, null, null), (row.PatientId, row.Resource, row.Action));
    }
}

/// <summary>Evolution routes: author names, paging, per-resource read audit, tenant and patient isolation.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class MedicalRecordsEvolutionRoutesTests(ApiFixture api) : MedicalRecordsTestBase(api)
{
    private async Task<string> NameOfAsync(Guid userId) =>
        await ScalarAsync<string>("SELECT full_name FROM identity.users WHERE id = @u", ("u", userId));

    [Fact]
    public async Task List_is_newest_first_paged_and_carries_author_names_for_evolutions_and_addenda()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var token = scene.Clinician.Token;
        var first = await EvolutionOkAsync(token, scene, "First");
        await EvolutionOkAsync(token, scene, "Second");
        await EvolutionOkAsync(token, scene, "Third");
        await PostJsonAsync(token, Url(scene, $"/evolutions/{first.Id}/addenda"), new { reason = "r", text = "t" });

        var page1 = await ReadAsync<EvolutionPage>(await GetAsync(token, Url(scene, "/evolutions?pageSize=2")));
        var page2 = await ReadAsync<EvolutionPage>(await GetAsync(token, Url(scene, "/evolutions?pageSize=2&page=2")));
        var capped = await ReadAsync<EvolutionPage>(await GetAsync(token, Url(scene, "/evolutions?pageSize=500")));

        var name = await NameOfAsync(scene.Clinician.UserId);
        Assert.Equal(3, page1.Total);
        Assert.Equal(["Third", "Second"], page1.Items.Select(e => e.Text));
        var oldest = Assert.Single(page2.Items);
        Assert.Equal(first.Id, oldest.Id);
        Assert.Equal(name, oldest.AuthorName);
        Assert.Equal(name, Assert.Single(oldest.Addenda).AuthorName);
        Assert.Equal(50, capped.PageSize);
    }

    [Fact]
    public async Task Author_name_is_also_returned_by_the_create_routes()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);

        var addendum = await ReadAsync<AddendumResponse>(
            await PostJsonAsync(scene.Clinician.Token, Url(scene, $"/evolutions/{evolution.Id}/addenda"), new { reason = "r", text = "t" }),
            HttpStatusCode.Created);

        var name = await NameOfAsync(scene.Clinician.UserId);
        Assert.Equal((name, name), (evolution.AuthorName, addendum.AuthorName));
    }

    [Fact]
    public async Task Detail_returns_the_evolution_with_addenda_and_audits_the_read()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene, "Detailed");
        await PostJsonAsync(scene.Clinician.Token, Url(scene, $"/evolutions/{evolution.Id}/addenda"), new { reason = "r", text = "t" });
        var before = await ClinicalEventsAsync(scene.Clinician.UserId, "read", scene.PatientId);

        var detail = await ReadAsync<EvolutionResponse>(await GetAsync(scene.Clinician.Token, Url(scene, $"/evolutions/{evolution.Id}")));
        await ReadAsync<EvolutionPage>(await GetAsync(scene.Clinician.Token, Url(scene, "/evolutions")));

        Assert.Equal(("Detailed", 1), (detail.Text, detail.Addenda.Count));
        Assert.Equal(before + 2, await ClinicalEventsAsync(scene.Clinician.UserId, "read", scene.PatientId));
    }

    [Fact]
    public async Task Evolution_of_another_patient_or_unknown_is_404()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var (other, _) = await NewScopedSceneAsync();
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);

        var wrongPatient = await GetAsync(other.Clinician.Token, Url(other, $"/evolutions/{evolution.Id}"));
        var unknown = await GetAsync(scene.Clinician.Token, Url(scene, $"/evolutions/{Guid.NewGuid()}"));

        Assert.Equal(HttpStatusCode.NotFound, wrongPatient.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task List_without_a_record_is_empty()
    {
        var (scene, _) = await NewScopedSceneAsync();

        var page = await ReadAsync<EvolutionPage>(await GetAsync(scene.Clinician.Token, Url(scene, "/evolutions")));

        Assert.Equal((0, 0), (page.Total, page.Items.Count));
    }

    [Fact]
    public async Task Each_org_lists_only_its_own_evolutions_on_the_new_route()
    {
        var (sceneA, _) = await NewScopedSceneAsync(TenantA);
        var (sceneB, _) = await NewScopedSceneAsync(TenantB);
        var idsOfA = new[] { (await EvolutionOkAsync(sceneA.Clinician.Token, sceneA)).Id };
        var idsOfB = new[] { (await EvolutionOkAsync(sceneB.Clinician.Token, sceneB)).Id };
        var scenes = new Dictionary<Guid, Scene> { [TenantA] = sceneA, [TenantB] = sceneB };

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant => (await ReadAsync<EvolutionPage>(await GetAsync(scenes[tenant].Clinician.Token, Url(scenes[tenant], "/evolutions")))).Items.Select(e => e.Id).ToList(),
            TenantA,
            idsOfA,
            TenantB,
            idsOfB);
    }

    [Fact]
    public async Task Member_directory_returns_names_in_one_call_and_hides_other_tenants()
    {
        var (sceneA, _) = await NewScopedSceneAsync(TenantA);
        var (sceneB, _) = await NewScopedSceneAsync(TenantB);
        await using var scope = Api.Services.CreateAsyncScope();
        var directory = scope.ServiceProvider.GetRequiredService<IMembershipDirectory>();

        var names = await directory.FindNamesAsync(TenantA, [sceneA.Clinician.UserId, sceneB.Clinician.UserId, Guid.NewGuid()], Ct);

        Assert.Equal([sceneA.Clinician.UserId], names.Keys);
        Assert.Empty(await directory.FindNamesAsync(TenantA, [], Ct));
    }
}
