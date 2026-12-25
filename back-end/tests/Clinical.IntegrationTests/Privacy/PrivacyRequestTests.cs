using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Privacy;

namespace Clinical.IntegrationTests.Privacy;

/// <summary>Data subject requests (task 3.1).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class PrivacyRequestTests(ApiFixture api) : PrivacyTestBase(api)
{
    [Fact]
    public async Task Subject_opens_a_request_that_is_open_with_a_15_day_deadline_and_audited()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);

        var request = await OpenOwnAsync(subject, "correction", "My birth date is wrong.");

        Assert.Equal("open", request.Status);
        Assert.Equal(TimeSpan.FromDays(15), request.DueAt - request.OpenedAt);
        Assert.Equal(subject.PatientId, request.PatientId);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'privacy_request_opened'", ("id", subject.PatientId)));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("delete-everything", "x")]
    [InlineData("correction", " ")]
    public async Task Invalid_type_or_missing_correction_text_answers_400(string? type, string? details)
    {
        var subject = await NewLinkedSubjectAsync(TenantA);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/me/privacy/requests", subject.Token, new OpenRequestRequest(type, details));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Desk_opens_a_request_for_the_patient_and_a_clinician_cannot()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);

        var opened = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{subject.PatientId}/privacy-requests", await TokenAsync(TeamRole.Secretary), new OpenRequestRequest("erasure", null));
        var denied = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{subject.PatientId}/privacy-requests", await TokenAsync(TeamRole.Clinician), new OpenRequestRequest("erasure", null));

        Assert.Equal(HttpStatusCode.Created, opened.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var created = await ReadAsync<PrivacyRequestResponse>(opened);
        Assert.Equal(("erasure", "open"), (created.Type, created.Status));
    }

    [Fact]
    public async Task Legal_guardian_opens_a_request_for_the_minor()
    {
        var guardian = await NewLinkedSubjectAsync(TenantA, "Guardian Parent");
        var minor = await CreateOkAsync(await TokenAsync(TeamRole.Admin), MinorRequest(guardian.PatientId));
        await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians/{guardian.PatientId}/verify", await TokenAsync(TeamRole.Secretary), null);

        var request = await OpenOwnAsync(guardian, "correction", "Wrong name.", onBehalfOf: minor.Id);

        Assert.Equal(minor.Id, request.PatientId);
        Assert.Equal(guardian.UserId, await ScalarAsync<Guid>("SELECT opened_by FROM patients.data_subject_requests WHERE id = @id", ("id", request.Id)));
    }

    [Fact]
    public async Task Staff_lists_filters_and_resolves_with_an_answer()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var request = await OpenOwnAsync(subject, "correction", "Fix my name.");
        var token = await TokenAsync(TeamRole.Secretary);

        var open = await ReadAsync<PrivacyRequestPage>(await Client.SendAsync(HttpMethod.Get, "/api/privacy-requests?status=open&pageSize=50", token));
        var resolved = await Client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{request.Id}/resolve", token, new ResolveRequestRequest("Name corrected.", null));
        var done = await ReadAsync<PrivacyRequestPage>(await Client.SendAsync(HttpMethod.Get, "/api/privacy-requests?status=done&pageSize=50", token));
        var again = await Client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{request.Id}/resolve", token, new ResolveRequestRequest("Again.", null));

        Assert.Contains(open.Items, item => item.Id == request.Id);
        Assert.Equal(HttpStatusCode.OK, resolved.StatusCode);
        var item = Assert.Single(done.Items, i => i.Id == request.Id);
        Assert.Equal(("done", "Name corrected."), (item.Status, item.Response));
        Assert.NotNull(item.ResolvedAt);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Resolve_needs_an_answer_and_reject_records_the_reason()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var first = await OpenOwnAsync(subject, "correction", "One.");
        var second = await OpenOwnAsync(subject, "correction", "Two.");
        var token = await TokenAsync(TeamRole.Admin);

        var empty = await Client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{first.Id}/resolve", token, new ResolveRequestRequest(" ", null));
        var rejected = await Client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{second.Id}/reject", token, new RejectRequestRequest("Not enough evidence."));
        var badStatus = await Client.SendAsync(HttpMethod.Get, "/api/privacy-requests?status=weird", token);

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal("rejected", (await ReadAsync<PrivacyRequestResponse>(rejected)).Status);
        Assert.Equal(HttpStatusCode.BadRequest, badStatus.StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'privacy_request_rejected'", ("id", subject.PatientId)));
    }

    [Fact]
    public async Task Clinician_cannot_list_or_resolve()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var request = await OpenOwnAsync(subject, "correction", "x");
        var token = await TokenAsync(TeamRole.Clinician);

        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, "/api/privacy-requests", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{request.Id}/resolve", token, new ResolveRequestRequest("x", null))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{request.Id}/reject", token, new RejectRequestRequest("x"))).StatusCode);
    }

    [Fact]
    public async Task Requests_are_isolated_between_tenants()
    {
        var subjectA = await NewLinkedSubjectAsync(TenantA);
        var subjectB = await NewLinkedSubjectAsync(TenantB);
        var requestA = await OpenOwnAsync(subjectA, "correction", "A");
        var requestB = await OpenOwnAsync(subjectB, "correction", "B");
        var tokenA = await TokenAsync(TeamRole.Secretary, TenantA);
        var tokenB = await TokenAsync(TeamRole.Secretary, TenantB);
        var tokens = new Dictionary<Guid, string> { [TenantA] = tokenA, [TenantB] = tokenB };

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant =>
            {
                var page = await ReadAsync<PrivacyRequestPage>(await Client.SendAsync(HttpMethod.Get, "/api/privacy-requests?status=open&pageSize=50", tokens[tenant]));
                return page.Items.Where(i => i.Id == requestA.Id || i.Id == requestB.Id).Select(i => i.Id).ToList();
            },
            TenantA, [requestA.Id], TenantB, [requestB.Id]);

        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{requestB.Id}/resolve", tokenA, new ResolveRequestRequest("x", null))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{requestB.Id}/reject", tokenA, new RejectRequestRequest("x"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Post, $"/api/patients/{subjectB.PatientId}/privacy-requests", tokenA, new OpenRequestRequest("export", null))).StatusCode);
        var own = await ReadAsync<List<PrivacyRequestResponse>>(await Client.SendAsync(HttpMethod.Get, "/api/me/privacy/requests", subjectA.Token));
        Assert.Equal([requestA.Id], own.Select(r => r.Id));
    }
}
