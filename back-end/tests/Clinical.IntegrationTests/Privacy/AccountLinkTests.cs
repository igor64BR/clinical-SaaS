using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.Identity.Endpoints;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Privacy;
using Clinical.Patients.Registry;

namespace Clinical.IntegrationTests.Privacy;

/// <summary>Account to patient link (task 2.1).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class AccountLinkTests(ApiFixture api) : PrivacyTestBase(api)
{
    private async Task<(Guid PatientId, string Email, Guid UserId)> ArrangeAsync(Guid tenant, string? patientEmail = null)
    {
        var userId = Guid.NewGuid();
        var email = await IdentityTestData.InsertUserAsync(Database, userId);
        var admin = await TokenAsync(TeamRole.Admin, tenant);
        var patient = await CreateOkAsync(admin, new PatientRequest("Link Subject", null, NewCpf(), new DateOnly(1990, 1, 1), patientEmail ?? email, NewMobile(), null, null));
        return (patient.Id, email, userId);
    }

    private async Task<HttpResponseMessage> AskAsync(Guid patientId, string email, Guid? tenant = null) =>
        await Client.SendAsync(HttpMethod.Post, $"/api/patients/{patientId}/account-link", await TokenAsync(TeamRole.Secretary, tenant ?? TenantA), new AccountLinkRequest(email));

    private async Task<HttpResponseMessage> ConfirmAsync(string accountEmail, string token) =>
        await Client.SendAsync(HttpMethod.Post, "/api/me/account-link/confirm", (await Client.LoginOkAsync(accountEmail)).AccessToken, new AccountLinkConfirmRequest(token));

    private Task<long> LinkedCountAsync(Guid patientId) =>
        ScalarAsync<long>("SELECT count(*) FROM patients.patients WHERE id = @id AND user_id IS NOT NULL", ("id", patientId));

    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Admin)]
    public async Task Desk_request_creates_a_pending_link_and_mails_a_token_without_linking(TeamRole role)
    {
        var (patientId, email, _) = await ArrangeAsync(TenantA);
        var token = await TokenAsync(role);

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{patientId}/account-link", token, new AccountLinkRequest(email.ToUpperInvariant()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AccountLinkResponse>(Ct);
        Assert.Equal("pending", body!.Status);
        Assert.InRange((body.ExpiresAt!.Value - DateTimeOffset.UtcNow).TotalHours, 71.9, 72.1);
        Assert.Equal(0L, await LinkedCountAsync(patientId));
        var mailed = await LinkTokenAsync(email);
        var stored = await ScalarAsync<string>("SELECT token_hash FROM patients.patient_account_links WHERE patient_id = @id AND status = 'pending'", ("id", patientId));
        Assert.Equal(AccountLinkEndpoints.HashToken(mailed), stored);
        Assert.DoesNotContain(mailed, stored, StringComparison.Ordinal);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'account_link_requested'", ("id", patientId)));
    }

    [Fact]
    public async Task Account_confirms_with_the_token_then_holds_privacy_self_and_the_token_is_spent()
    {
        var (patientId, email, userId) = await ArrangeAsync(TenantA);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(patientId, email)).StatusCode);
        var token = await LinkTokenAsync(email);

        var confirmed = await ConfirmAsync(email, token);

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        var body = await confirmed.Content.ReadFromJsonAsync<AccountLinkConfirmResponse>(Ct);
        Assert.Equal(new AccountLinkConfirmResponse(patientId, TenantA), body);
        Assert.Equal(userId, await ScalarAsync<Guid>("SELECT user_id FROM patients.patients WHERE id = @id", ("id", patientId)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'account_linked' AND user_id = @u", ("id", patientId), ("u", userId)));
        var session = await Client.LoginOkAsync(email);
        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Get, "/api/me/privacy", session.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ConfirmAsync(email, token)).StatusCode);
    }

    [Fact]
    public async Task Another_account_cannot_confirm_the_token()
    {
        var (patientId, email, _) = await ArrangeAsync(TenantA);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(patientId, email)).StatusCode);
        var intruder = await IdentityTestData.InsertUserAsync(Database, Guid.NewGuid());

        var response = await ConfirmAsync(intruder, await LinkTokenAsync(email));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0L, await LinkedCountAsync(patientId));
    }

    [Fact]
    public async Task Expired_token_answers_404_and_links_nothing()
    {
        var (patientId, email, _) = await ArrangeAsync(TenantA);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(patientId, email)).StatusCode);
        await ExecAsync("UPDATE patients.patient_account_links SET expires_at = now() - interval '1 minute' WHERE patient_id = @id", ("id", patientId));

        var response = await ConfirmAsync(email, await LinkTokenAsync(email));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0L, await LinkedCountAsync(patientId));
    }

    [Fact]
    public async Task New_request_replaces_the_previous_token()
    {
        var (patientId, email, _) = await ArrangeAsync(TenantA);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(patientId, email)).StatusCode);
        var first = await LinkTokenAsync(email);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(patientId, email)).StatusCode);
        var second = await LinkTokenAsync(email);

        Assert.NotEqual(first, second);
        Assert.Equal(HttpStatusCode.NotFound, (await ConfirmAsync(email, first)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ConfirmAsync(email, second)).StatusCode);
    }

    [Fact]
    public async Task Secretary_attack_changing_the_email_gets_no_export()
    {
        // The secretary points the record to an account she controls and asks the link: without the confirmation nothing opens.
        var (patientId, _, _) = await ArrangeAsync(TenantA, "real.owner@example.test");
        await InsertEvolutionAsync(TenantA, patientId, "Clinical secret");
        var attacker = await IdentityTestData.InsertUserAsync(Database, Guid.NewGuid());
        var secretary = await TokenAsync(TeamRole.Secretary);
        var record = await Client.SendAsync(HttpMethod.Get, $"/api/patients/{patientId}", secretary);
        var current = (await record.Content.ReadFromJsonAsync<PatientResponse>(Ct))!;
        var edit = new PatientUpdateRequest(current.FullName, null, current.BirthDate, attacker, current.Mobile, null);
        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Put, $"/api/patients/{patientId}", secretary, edit)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(patientId, attacker)).StatusCode);

        var session = await Client.LoginOkAsync(attacker);
        var export = await Client.SendAsync(HttpMethod.Post, "/api/me/privacy/requests", session.AccessToken, new OpenRequestRequest("export", null));

        Assert.True(export.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden, $"Unexpected {(int)export.StatusCode}");
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM patients.data_exports WHERE patient_id = @id", ("id", patientId)));
        Assert.Equal(0L, await LinkedCountAsync(patientId));
    }

    [Fact]
    public async Task Changing_the_email_of_a_pending_or_active_link_answers_409()
    {
        var (patientId, email, _) = await ArrangeAsync(TenantA);
        var secretary = await TokenAsync(TeamRole.Secretary);
        var current = (await (await Client.SendAsync(HttpMethod.Get, $"/api/patients/{patientId}", secretary)).Content.ReadFromJsonAsync<PatientResponse>(Ct))!;
        var other = new PatientUpdateRequest(current.FullName, null, current.BirthDate, "changed@example.test", current.Mobile, null);
        var sameEmailOtherName = new PatientUpdateRequest("Renamed Subject", null, current.BirthDate, email.ToUpperInvariant(), current.Mobile, null);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(patientId, email)).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await Client.SendAsync(HttpMethod.Put, $"/api/patients/{patientId}", secretary, other)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Put, $"/api/patients/{patientId}", secretary, sameEmailOtherName)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await ConfirmAsync(email, await LinkTokenAsync(email))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Client.SendAsync(HttpMethod.Put, $"/api/patients/{patientId}", secretary, other)).StatusCode);
    }

    [Fact]
    public async Task Desk_unlinks_and_the_account_loses_subject_access_and_the_unlink_is_audited()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var secretary = await TokenAsync(TeamRole.Secretary);

        var response = await Client.SendAsync(HttpMethod.Delete, $"/api/patients/{subject.PatientId}/account-link", secretary);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0L, await LinkedCountAsync(subject.PatientId));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM patients.patient_account_links WHERE patient_id = @id", ("id", subject.PatientId)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'account_unlinked'", ("id", subject.PatientId)));
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, "/api/me/privacy", subject.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Delete, $"/api/patients/{subject.PatientId}/account-link", secretary)).StatusCode);
    }

    [Fact]
    public async Task Desk_unlink_of_a_pending_link_invalidates_the_token()
    {
        var (patientId, email, _) = await ArrangeAsync(TenantA);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(patientId, email)).StatusCode);
        var token = await LinkTokenAsync(email);

        Assert.Equal(HttpStatusCode.NoContent, (await Client.SendAsync(HttpMethod.Delete, $"/api/patients/{patientId}/account-link", await TokenAsync(TeamRole.Secretary))).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await ConfirmAsync(email, token)).StatusCode);
        Assert.Equal(0L, await LinkedCountAsync(patientId));
    }

    [Fact]
    public async Task Subject_unlinks_the_own_account()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);

        var response = await Client.SendAsync(HttpMethod.Delete, "/api/me/account-link", subject.Token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0L, await LinkedCountAsync(subject.PatientId));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'account_unlinked' AND user_id = @u", ("id", subject.PatientId), ("u", subject.UserId)));
    }

    [Fact]
    public async Task Desk_reads_the_link_state()
    {
        var (patientId, email, _) = await ArrangeAsync(TenantA);
        var secretary = await TokenAsync(TeamRole.Secretary);
        async Task<string> StateAsync() => (await (await Client.SendAsync(HttpMethod.Get, $"/api/patients/{patientId}/account-link", secretary)).Content.ReadFromJsonAsync<AccountLinkResponse>(Ct))!.Status;

        Assert.Equal("none", await StateAsync());
        await AskAsync(patientId, email);
        Assert.Equal("pending", await StateAsync());
        await ConfirmAsync(email, await LinkTokenAsync(email));
        Assert.Equal("active", await StateAsync());
    }

    [Fact]
    public async Task Link_endpoints_of_another_org_answer_404()
    {
        var (foreign, email, _) = await ArrangeAsync(TenantB);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(foreign, email, TenantB)).StatusCode);
        var secretaryOfA = await TokenAsync(TeamRole.Secretary, TenantA);

        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, $"/api/patients/{foreign}/account-link", secretaryOfA)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Delete, $"/api/patients/{foreign}/account-link", secretaryOfA)).StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM patients.patient_account_links WHERE patient_id = @id", ("id", foreign)));
    }

    [Fact]
    public async Task Staff_of_org_A_cannot_confirm_a_token_of_org_B()
    {
        var (foreign, email, _) = await ArrangeAsync(TenantB);
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(foreign, email, TenantB)).StatusCode);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/me/account-link/confirm", await TokenAsync(TeamRole.Admin, TenantA), new AccountLinkConfirmRequest(await LinkTokenAsync(email)));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0L, await LinkedCountAsync(foreign));
    }

    [Fact]
    public async Task Subject_of_org_A_unlinks_nothing_in_org_B()
    {
        var subjectA = await NewLinkedSubjectAsync(TenantA);
        var subjectB = await NewLinkedSubjectAsync(TenantB);

        Assert.Equal(HttpStatusCode.NoContent, (await Client.SendAsync(HttpMethod.Delete, "/api/me/account-link", subjectA.Token)).StatusCode);

        Assert.Equal(1L, await LinkedCountAsync(subjectB.PatientId));
    }

    [Fact]
    public async Task Different_email_answers_409_and_links_nothing()
    {
        var (patientId, _, _) = await ArrangeAsync(TenantA, "someone.else@example.test");
        var otherAccount = await IdentityTestData.InsertUserAsync(Database, Guid.NewGuid());
        var token = await TokenAsync(TeamRole.Secretary);

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{patientId}/account-link", token, new AccountLinkRequest(otherAccount));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM patients.patients WHERE id = @id AND user_id IS NOT NULL", ("id", patientId)));
    }

    [Fact]
    public async Task Unknown_account_answers_404_and_blank_email_400()
    {
        var (patientId, _, _) = await ArrangeAsync(TenantA, "nobody@example.test");
        var token = await TokenAsync(TeamRole.Secretary);

        var unknown = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{patientId}/account-link", token, new AccountLinkRequest("nobody@example.test"));
        var blank = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{patientId}/account-link", token, new AccountLinkRequest(" "));

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
    }

    [Fact]
    public async Task One_account_cannot_be_linked_to_two_patients_of_the_same_org()
    {
        var (first, email, _) = await ArrangeAsync(TenantA);
        var admin = await TokenAsync(TeamRole.Admin);
        var second = await CreateOkAsync(admin, new PatientRequest("Second Record", null, NewCpf(), new DateOnly(1991, 2, 2), email, NewMobile(), null, null));
        var token = await TokenAsync(TeamRole.Secretary);
        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Post, $"/api/patients/{first}/account-link", token, new AccountLinkRequest(email))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ConfirmAsync(email, await LinkTokenAsync(email))).StatusCode);

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{second.Id}/account-link", token, new AccountLinkRequest(email));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Clinician_cannot_link()
    {
        var (patientId, email, _) = await ArrangeAsync(TenantA);
        var token = await TokenAsync(TeamRole.Clinician);

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{patientId}/account-link", token, new AccountLinkRequest(email));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Patient_of_another_org_answers_404_and_links_nothing()
    {
        var (foreign, email, _) = await ArrangeAsync(TenantB);
        var token = await TokenAsync(TeamRole.Secretary, TenantA);

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{foreign}/account-link", token, new AccountLinkRequest(email));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM patients.patients WHERE id = @id AND user_id IS NOT NULL", ("id", foreign)));
    }

    [Fact]
    public async Task Linked_account_signs_in_with_the_organization_and_no_unit()
    {
        var subject = await NewLinkedSubjectAsync(TenantB);

        var session = await Client.LoginOkAsync(subject.Email);

        Assert.Equal(TenantB.ToString(), session.Jwt().Claim("tid"));
        Assert.Null(session.Jwt().Claim("uid"));
    }

    [Fact]
    public async Task Linked_account_keeps_the_organization_on_refresh()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var (login, session) = await Client.LoginAsync(subject.Email);

        var refreshed = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: login.RefreshCookieFrom());

        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var next = await refreshed.Content.ReadFromJsonAsync<SessionResponse>(Ct);
        Assert.NotNull(next);
        Assert.Equal(TenantA.ToString(), next.Jwt().Claim("tid"));
        Assert.Null(next.Jwt().Claim("uid"));
        Assert.NotNull(session);
    }

    [Fact]
    public async Task Linked_account_of_org_A_is_not_a_subject_in_org_B()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var foreignPatient = await CreateOkAsync(await TokenAsync(TeamRole.Admin, TenantB), AdultRequest("Other Org"));

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy?patientId={foreignPatient.Id}", subject.Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
