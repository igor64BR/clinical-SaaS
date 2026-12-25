using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Privacy;
using Clinical.Patients.Registry;

namespace Clinical.IntegrationTests.Privacy;

/// <summary>Anonymization with the medical record kept (task 4.1).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class ErasureTests(ApiFixture api) : PrivacyTestBase(api)
{
    private async Task<(Subject Subject, PrivacyRequestResponse Request, Guid Future, Guid Past)> ArrangeAsync(Guid tenant)
    {
        var subject = await NewLinkedSubjectAsync(tenant, "Erase Me");
        await InsertEvolutionAsync(tenant, subject.PatientId, "Clinical note to keep");
        var past = await InsertAppointmentAsync(tenant, subject.PatientId, DateTimeOffset.UtcNow.AddDays(-5), "Completed");
        var future = await InsertAppointmentAsync(tenant, subject.PatientId, DateTimeOffset.UtcNow.AddDays(5), "Confirmed");
        await InsertChargeAsync(tenant, subject.PatientId, past, 9000);
        return (subject, await OpenOwnAsync(subject, "erasure"), future, past);
    }

    private Task<HttpResponseMessage> ResolveAsync(string token, Guid requestId, bool? confirm) =>
        Client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{requestId}/resolve", token, new ResolveRequestRequest(null, confirm));

    [Fact]
    public async Task Admin_anonymizes_the_registry_and_keeps_record_payments_and_trails()
    {
        var (subject, request, future, past) = await ArrangeAsync(TenantA);

        var response = await ResolveAsync(await TokenAsync(TeamRole.Admin), request.Id, true);

        var done = await ReadAsync<PrivacyRequestResponse>(response);
        Assert.Equal("done", done.Status);
        Assert.Contains("art. 16", done.LegalBasis);
        Assert.StartsWith("Titular anonimizado ", await ScalarAsync<string>("SELECT full_name FROM patients.patients WHERE id = @id", ("id", subject.PatientId)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM patients.patients WHERE id = @id AND social_name IS NULL AND email IS NULL AND street IS NULL AND cep IS NULL AND user_id IS NULL AND length(cpf_cipher) = 0 AND length(mobile_cipher) = 0 AND length(mobile_index) = 0 AND anonymized_at IS NOT NULL", ("id", subject.PatientId)));
        Assert.Equal("CancelledByClinic", await ScalarAsync<string>("SELECT status FROM scheduling.appointments WHERE id = @id", ("id", future)));
        Assert.Equal("Completed", await ScalarAsync<string>("SELECT status FROM scheduling.appointments WHERE id = @id", ("id", past)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM medical_records.evolutions e JOIN medical_records.medical_records r ON r.id = e.medical_record_id WHERE r.patient_id = @id AND e.text = 'Clinical note to keep'", ("id", subject.PatientId)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM payments.charges WHERE patient_id = @id AND amount_cents = 9000", ("id", subject.PatientId)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'anonymized'", ("id", subject.PatientId)));
        Assert.True(await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id", ("id", subject.PatientId)) >= 3);
    }

    [Fact]
    public async Task Anonymized_patient_still_reads_and_the_account_loses_the_self_endpoints()
    {
        var (subject, request, _, _) = await ArrangeAsync(TenantA);
        await ResolveAsync(await TokenAsync(TeamRole.Admin), request.Id, true);

        var patient = await Client.SendAsync(HttpMethod.Get, $"/api/patients/{subject.PatientId}", await TokenAsync(TeamRole.Secretary));
        var self = await Client.SendAsync(HttpMethod.Get, "/api/me/privacy", subject.Token);
        var edit = await Client.SendAsync(HttpMethod.Put, $"/api/patients/{subject.PatientId}", await TokenAsync(TeamRole.Secretary), new PatientUpdateRequest("Back Again", null, new DateOnly(1990, 1, 1), null, NewMobile(), null));

        var body = await ReadAsync<PatientResponse>(patient);
        Assert.StartsWith("Titular anonimizado", body.FullName);
        Assert.Equal(string.Empty, body.Cpf);
        Assert.Equal(HttpStatusCode.Forbidden, self.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, edit.StatusCode);
    }

    [Fact]
    public async Task Previous_export_files_are_purged_with_the_registry()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var export = await OpenOwnAsync(subject, "export");
        var erasure = await OpenOwnAsync(subject, "erasure");

        await ResolveAsync(await TokenAsync(TeamRole.Admin), erasure.Id, true);

        Assert.Equal(0, await ScalarAsync<int>("SELECT length(payload) FROM patients.data_exports WHERE id = @id", ("id", export.ExportId!.Value)));
    }

    [Fact]
    public async Task Secretary_gets_403_and_the_denial_is_audited_and_nothing_changes()
    {
        var (subject, request, future, _) = await ArrangeAsync(TenantA);

        var response = await ResolveAsync(await TokenAsync(TeamRole.Secretary), request.Id, true);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE permission = 'privacy.erase' AND route LIKE '%resolve%' AND tenant_id = @t", ("t", TenantA)) >= 1);
        Assert.Equal("Erase Me", await ScalarAsync<string>("SELECT full_name FROM patients.patients WHERE id = @id", ("id", subject.PatientId)));
        Assert.Equal("Confirmed", await ScalarAsync<string>("SELECT status FROM scheduling.appointments WHERE id = @id", ("id", future)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task Without_confirm_the_answer_is_400_and_nothing_changes(bool? confirm)
    {
        var (subject, request, _, _) = await ArrangeAsync(TenantA);

        var response = await ResolveAsync(await TokenAsync(TeamRole.Admin), request.Id, confirm);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Erase Me", await ScalarAsync<string>("SELECT full_name FROM patients.patients WHERE id = @id", ("id", subject.PatientId)));
        Assert.Equal("open", await ScalarAsync<string>("SELECT status FROM patients.data_subject_requests WHERE id = @id", ("id", request.Id)));
    }

    [Fact]
    public async Task Admin_of_another_org_cannot_erase_and_the_patient_stays_intact()
    {
        var (subject, request, future, _) = await ArrangeAsync(TenantB);

        var response = await ResolveAsync(await TokenAsync(TeamRole.Admin, TenantA), request.Id, true);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Erase Me", await ScalarAsync<string>("SELECT full_name FROM patients.patients WHERE id = @id", ("id", subject.PatientId)));
        Assert.Equal("Confirmed", await ScalarAsync<string>("SELECT status FROM scheduling.appointments WHERE id = @id", ("id", future)));
    }

    [Fact]
    public async Task Closed_request_cannot_be_erased_twice()
    {
        var (_, request, _, _) = await ArrangeAsync(TenantA);
        var admin = await TokenAsync(TeamRole.Admin);
        await ResolveAsync(admin, request.Id, true);

        var second = await ResolveAsync(admin, request.Id, true);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }
}
