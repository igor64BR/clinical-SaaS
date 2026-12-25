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

    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Admin)]
    public async Task Desk_links_the_account_with_the_same_verified_email_and_audits(TeamRole role)
    {
        var (patientId, email, userId) = await ArrangeAsync(TenantA);
        var token = await TokenAsync(role);

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{patientId}/account-link", token, new AccountLinkRequest(email.ToUpperInvariant()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(userId, await ScalarAsync<Guid>("SELECT user_id FROM patients.patients WHERE id = @id", ("id", patientId)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'account_linked'", ("id", patientId)));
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
