using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Privacy;
using Clinical.Patients.Registry;

namespace Clinical.IntegrationTests.Privacy;

/// <summary>Versioned consent (task 2.2).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class ConsentTests(ApiFixture api) : PrivacyTestBase(api)
{
    private async Task AcceptAsync(Subject subject, string document, string version = "1", Guid? onBehalfOf = null)
    {
        var url = onBehalfOf is null ? "/api/me/privacy/consents" : $"/api/me/privacy/consents?patientId={onBehalfOf}";
        var response = await Client.SendAsync(HttpMethod.Post, url, subject.Token, new ConsentRequest(document, version));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Ct));
    }

    private async Task<PrivacyStatusResponse> StatusAsync(Subject subject) =>
        await ReadAsync<PrivacyStatusResponse>(await Client.SendAsync(HttpMethod.Get, "/api/me/privacy", subject.Token));

    [Fact]
    public async Task Consent_is_required_until_both_current_documents_are_accepted()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        Assert.True((await StatusAsync(subject)).ConsentRequired);

        await AcceptAsync(subject, "terms");
        Assert.True((await StatusAsync(subject)).ConsentRequired);

        await AcceptAsync(subject, "privacy");
        var status = await StatusAsync(subject);

        Assert.False(status.ConsentRequired);
        Assert.Equal(subject.PatientId, status.PatientId);
        Assert.Equal("1", status.TermsVersion);
    }

    [Fact]
    public async Task Accepting_records_document_version_basis_channel_and_author_and_audits()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);

        await AcceptAsync(subject, "privacy");

        var consents = await ReadAsync<List<ConsentResponse>>(await Client.SendAsync(HttpMethod.Get, "/api/me/privacy/consents", subject.Token));
        var consent = Assert.Single(consents);
        Assert.Equal(("privacy", "1", "consent", "app"), (consent.Document, consent.Version, consent.LegalBasis, consent.Channel));
        Assert.Equal(subject.UserId, await ScalarAsync<Guid>("SELECT recorded_by FROM patients.consents WHERE id = @id", ("id", consent.Id)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'consent_accepted'", ("id", subject.PatientId)));
    }

    [Fact]
    public async Task Accepting_twice_does_not_append_a_second_row()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);

        await AcceptAsync(subject, "terms");
        await AcceptAsync(subject, "terms");

        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM patients.consents WHERE patient_id = @id", ("id", subject.PatientId)));
    }

    [Fact]
    public async Task A_new_current_version_asks_for_a_new_acceptance()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        await ExecAsync(
            "INSERT INTO patients.consents (id, tenant_id, patient_id, document, version, purpose, legal_basis, accepted_at, channel, recorded_by) SELECT gen_random_uuid(), @t, @p, d, '0', 'x', 'consent', now(), 'app', @u FROM unnest(ARRAY['terms','privacy']) AS d",
            ("t", TenantA), ("p", subject.PatientId), ("u", subject.UserId));

        Assert.True((await StatusAsync(subject)).ConsentRequired);
    }

    [Theory]
    [InlineData("cookies", "1")]
    [InlineData("terms", "0")]
    [InlineData("terms", null)]
    public async Task Unknown_document_or_old_version_answers_400(string document, string? version)
    {
        var subject = await NewLinkedSubjectAsync(TenantA);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/me/privacy/consents", subject.Token, new ConsentRequest(document, version));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Legal_guardian_accepts_for_the_minor_and_a_stranger_cannot()
    {
        var guardian = await NewLinkedSubjectAsync(TenantA, "Guardian Adult");
        var admin = await TokenAsync(TeamRole.Admin);
        var minor = await CreateOkAsync(admin, MinorRequest(guardian.PatientId));
        var stranger = await NewLinkedSubjectAsync(TenantA, "Stranger");

        var pending = await Client.SendAsync(HttpMethod.Post, $"/api/me/privacy/consents?patientId={minor.Id}", guardian.Token, new ConsentRequest("terms", "1"));
        await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians/{guardian.PatientId}/verify", await TokenAsync(TeamRole.Secretary), null);
        await AcceptAsync(guardian, "terms", onBehalfOf: minor.Id);
        var denied = await Client.SendAsync(HttpMethod.Post, $"/api/me/privacy/consents?patientId={minor.Id}", stranger.Token, new ConsentRequest("terms", "1"));

        Assert.Equal(HttpStatusCode.NotFound, pending.StatusCode); // Guardianship still pending its document (RN-37).
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        Assert.Equal(guardian.UserId, await ScalarAsync<Guid>("SELECT recorded_by FROM patients.consents WHERE patient_id = @id", ("id", minor.Id)));
        var status = await StatusAsync(guardian);
        Assert.Contains(status.Dependents, dependent => dependent.PatientId == minor.Id);
    }

    [Fact]
    public async Task Consents_are_isolated_between_tenants()
    {
        var subjectA = await NewLinkedSubjectAsync(TenantA);
        var subjectB = await NewLinkedSubjectAsync(TenantB);
        await AcceptAsync(subjectA, "terms");
        await AcceptAsync(subjectB, "terms");
        await AcceptAsync(subjectB, "privacy");
        var tokens = new Dictionary<Guid, string> { [TenantA] = subjectA.Token, [TenantB] = subjectB.Token };
        var idsA = await ScalarIdsAsync(subjectA.PatientId);
        var idsB = await ScalarIdsAsync(subjectB.PatientId);

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant => (await ReadAsync<List<ConsentResponse>>(await Client.SendAsync(HttpMethod.Get, "/api/me/privacy/consents", tokens[tenant]))).Select(c => c.Id).ToList(),
            TenantA, idsA, TenantB, idsB);
        var cross = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/consents?patientId={subjectB.PatientId}", subjectA.Token);
        Assert.Equal(HttpStatusCode.NotFound, cross.StatusCode);
    }

    private async Task<List<Guid>> ScalarIdsAsync(Guid patientId)
    {
        var ids = new List<Guid>();
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new Npgsql.NpgsqlCommand("SELECT id FROM patients.consents WHERE patient_id = @id", connection);
        command.Parameters.AddWithValue("id", patientId);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            ids.Add(reader.GetGuid(0));
        }

        return ids;
    }
}
