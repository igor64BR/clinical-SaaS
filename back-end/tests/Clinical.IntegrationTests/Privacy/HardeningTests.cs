using System.Data.Common;
using System.Net;
using Clinical.Audit.Contracts;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Persistence;
using Clinical.Patients.Privacy;
using Clinical.Patients.Registry;
using Clinical.SharedKernel.Persistence;
using Clinical.SharedKernel.Privacy;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.IntegrationTests.Privacy;

/// <summary>Hardening of the LGPD rights (change fix-harden-lgpd-rights).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class HardeningTests(ApiFixture api) : PrivacyTestBase(api)
{
    private const string RemovedDetails = "[removido na anonimizacao]";

    private static Task<HttpResponseMessage> ResolveAsync(HttpClient client, string token, Guid requestId, string? response, bool? confirm) =>
        client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{requestId}/resolve", token, new ResolveRequestRequest(response, confirm));

    // ---- 1. purge -------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Purge_empties_expired_files_never_downloaded_and_leaves_valid_files_of_another_org()
    {
        var a = await NewLinkedSubjectAsync(TenantA);
        var b = await NewLinkedSubjectAsync(TenantB);
        var expired = (await OpenOwnAsync(a, "export")).ExportId!.Value;
        var valid = (await OpenOwnAsync(b, "export")).ExportId!.Value;
        await ExecAsync("UPDATE patients.data_exports SET expires_at = now() - interval '1 minute' WHERE id = @id", ("id", expired));

        var purged = await Api.Services.GetRequiredService<ExportPurger>().RunOnceAsync(Ct);

        Assert.True(purged >= 1);
        Assert.Equal(0, await ScalarAsync<int>("SELECT length(payload) FROM patients.data_exports WHERE id = @id", ("id", expired)));
        Assert.True(await ScalarAsync<int>("SELECT length(payload) FROM patients.data_exports WHERE id = @id", ("id", valid)) > 0);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @p AND tenant_id = @t AND action = 'export_purged'", ("p", a.PatientId), ("t", TenantA)));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @p AND action = 'export_purged'", ("p", b.PatientId)));
    }

    [Fact]
    public async Task Expired_files_of_both_orgs_are_purged_each_under_its_own_tenant()
    {
        var a = await NewLinkedSubjectAsync(TenantA);
        var b = await NewLinkedSubjectAsync(TenantB);
        var ofA = (await OpenOwnAsync(a, "export")).ExportId!.Value;
        var ofB = (await OpenOwnAsync(b, "export")).ExportId!.Value;
        await ExecAsync("UPDATE patients.data_exports SET expires_at = now() - interval '1 minute' WHERE id = ANY(@ids)", ("ids", new[] { ofA, ofB }));

        await Api.Services.GetRequiredService<ExportPurger>().RunOnceAsync(Ct);

        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM patients.data_exports WHERE id = ANY(@ids) AND length(payload) > 0", ("ids", new[] { ofA, ofB })));
        Assert.Equal(TenantB, await ScalarAsync<Guid>("SELECT tenant_id FROM audit.patient_changed_events WHERE patient_id = @p AND action = 'export_purged'", ("p", b.PatientId)));
    }

    // ---- 2. access log audit ----------------------------------------------------------------------------------------

    [Fact]
    public async Task Viewing_the_own_access_log_is_audited_and_not_listed_back()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);

        await Client.SendAsync(HttpMethod.Get, "/api/me/privacy/access-log", subject.Token);
        var page = await ReadAsync<AccessLogPage>(await Client.SendAsync(HttpMethod.Get, "/api/me/privacy/access-log", subject.Token));

        Assert.Equal(2L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @p AND user_id = @u AND action = 'access_log_viewed' AND changed_fields = 'self'", ("p", subject.PatientId), ("u", subject.UserId)));
        Assert.DoesNotContain(page.Items, i => i.Action == "access_log_viewed");
    }

    [Fact]
    public async Task Guardian_viewing_the_log_of_the_minor_is_audited_as_guardian()
    {
        var guardian = await NewLinkedSubjectAsync(TenantA, "Guardian Viewer");
        var minor = await CreateOkAsync(await TokenAsync(TeamRole.Admin), MinorRequest(guardian.PatientId));
        await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians/{guardian.PatientId}/verify", await TokenAsync(TeamRole.Secretary), null);

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/access-log?patientId={minor.Id}", guardian.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @p AND user_id = @u AND tenant_id = @t AND action = 'access_log_viewed' AND changed_fields = 'guardian'", ("p", minor.Id), ("u", guardian.UserId), ("t", TenantA)));
    }

    [Fact]
    public async Task Access_log_fails_closed_when_the_trail_cannot_be_written()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        using var factory = Api.WithWebHostBuilder(host => host.ConfigureServices(services =>
        {
            services.RemoveAll<IPatientChangeRecorder>();
            services.AddScoped<IPatientChangeRecorder, FailingChangeRecorder>();
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var response = await client.SendAsync(HttpMethod.Get, "/api/me/privacy/access-log", subject.Token);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("account_linked", await response.Content.ReadAsStringAsync(Ct));
    }

    // ---- 3. atomic erasure --------------------------------------------------------------------------------------------

    [Fact]
    public async Task Failure_in_a_step_rolls_the_whole_erasure_back()
    {
        var subject = await NewLinkedSubjectAsync(TenantA, "Keep Me Whole");
        var future = await InsertAppointmentAsync(TenantA, subject.PatientId, DateTimeOffset.UtcNow.AddDays(3), "Confirmed");
        var request = await OpenOwnAsync(subject, "erasure", "Please erase.");
        using var factory = Api.WithWebHostBuilder(host => host.ConfigureServices(services => services.AddScoped<IPatientErasureStep, FailingErasureStep>()));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var response = await ResolveAsync(client, await TokenAsync(TeamRole.Admin), request.Id, null, true);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("Confirmed", await ScalarAsync<string>("SELECT status FROM scheduling.appointments WHERE id = @id", ("id", future)));
        Assert.Equal("Keep Me Whole", await ScalarAsync<string>("SELECT full_name FROM patients.patients WHERE id = @id", ("id", subject.PatientId)));
        Assert.Equal(("open", "Please erase."), (await ScalarAsync<string>("SELECT status FROM patients.data_subject_requests WHERE id = @id", ("id", request.Id)), await ScalarAsync<string>("SELECT details FROM patients.data_subject_requests WHERE id = @id", ("id", request.Id))));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'anonymized'", ("id", subject.PatientId)));
    }

    // ---- 4. residues --------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Erasure_clears_request_texts_and_reduces_the_birth_date_to_the_year()
    {
        var subject = await NewLinkedSubjectAsync(TenantA, birth: new DateOnly(1985, 3, 14));
        var correction = await OpenOwnAsync(subject, "correction", "My street is Rua das Flores 12.");
        var erasure = await OpenOwnAsync(subject, "erasure", "Erase, I moved to Rua Nova 5.");

        Assert.Equal(HttpStatusCode.OK, (await ResolveAsync(Client, await TokenAsync(TeamRole.Admin), erasure.Id, null, true)).StatusCode);

        Assert.Equal(new DateOnly(1985, 1, 1), await ScalarAsync<DateOnly>("SELECT birth_date FROM patients.patients WHERE id = @id", ("id", subject.PatientId)));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM patients.data_subject_requests WHERE patient_id = @p AND details <> @removed", ("p", subject.PatientId), ("removed", RemovedDetails)));
        Assert.Equal(RemovedDetails, await ScalarAsync<string>("SELECT details FROM patients.data_subject_requests WHERE id = @id", ("id", correction.Id)));
        Assert.Contains("art. 16", await ScalarAsync<string>("SELECT legal_basis FROM patients.data_subject_requests WHERE id = @id", ("id", erasure.Id)));
    }

    [Fact]
    public async Task Minor_loses_the_anonymized_only_guardian_and_is_flagged()
    {
        var guardian = await NewLinkedSubjectAsync(TenantA, "Only Guardian");
        var admin = await TokenAsync(TeamRole.Admin);
        var minor = await CreateOkAsync(admin, MinorRequest(guardian.PatientId));
        var erasure = await OpenOwnAsync(guardian, "erasure");

        Assert.Equal(HttpStatusCode.OK, (await ResolveAsync(Client, admin, erasure.Id, null, true)).StatusCode);

        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM patients.guardianships WHERE guardian_patient_id = @g", ("g", guardian.PatientId)));
        var body = await ReadAsync<PatientResponse>(await Client.SendAsync(HttpMethod.Get, $"/api/patients/{minor.Id}", await TokenAsync(TeamRole.Secretary)));
        Assert.True(body.NeedsGuardian);
        Assert.Empty(body.Guardians);
    }

    [Fact]
    public async Task Minor_with_another_guardian_is_not_flagged_and_a_new_guardian_clears_the_flag()
    {
        var erased = await NewLinkedSubjectAsync(TenantA, "Erased Guardian");
        var other = await NewLinkedSubjectAsync(TenantA, "Other Guardian");
        var admin = await TokenAsync(TeamRole.Admin);
        var guarded = await CreateOkAsync(admin, MinorRequest(erased.PatientId));
        var alone = await CreateOkAsync(admin, MinorRequest(erased.PatientId));
        await Client.SendAsync(HttpMethod.Post, $"/api/patients/{guarded.Id}/guardians", admin, new GuardianRequest(other.PatientId));
        var erasure = await OpenOwnAsync(erased, "erasure");
        await ResolveAsync(Client, admin, erasure.Id, null, true);

        Assert.False(await ScalarAsync<bool>("SELECT needs_guardian FROM patients.patients WHERE id = @id", ("id", guarded.Id)));
        Assert.True(await ScalarAsync<bool>("SELECT needs_guardian FROM patients.patients WHERE id = @id", ("id", alone.Id)));

        var added = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{alone.Id}/guardians", admin, new GuardianRequest(other.PatientId));

        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        Assert.False(await ScalarAsync<bool>("SELECT needs_guardian FROM patients.patients WHERE id = @id", ("id", alone.Id)));
    }

    // ---- 5. no-store -------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Download_is_not_cacheable()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var export = await OpenOwnAsync(subject, "export");

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{export.ExportId}", subject.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Contains("no-cache", response.Headers.Pragma.Select(p => p.Name));
    }

    // ---- 6. export limit ---------------------------------------------------------------------------------------------

    [Fact]
    public async Task Second_export_within_24_hours_is_409_and_allowed_after_the_window()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var first = await OpenOwnAsync(subject, "export");

        var again = await Client.SendAsync(HttpMethod.Post, "/api/me/privacy/requests", subject.Token, new OpenRequestRequest("export", null));

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Contains("export_limit", await again.Content.ReadAsStringAsync(Ct));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM patients.data_exports WHERE patient_id = @p", ("p", subject.PatientId)));

        await ExecAsync("UPDATE patients.data_exports SET created_at = now() - interval '25 hours' WHERE id = @id", ("id", first.ExportId!.Value));
        var later = await Client.SendAsync(HttpMethod.Post, "/api/me/privacy/requests", subject.Token, new OpenRequestRequest("export", null));

        Assert.Equal(HttpStatusCode.Created, later.StatusCode);
    }

    [Fact]
    public async Task Export_limit_of_one_org_does_not_block_another_org()
    {
        var a = await NewLinkedSubjectAsync(TenantA);
        var b = await NewLinkedSubjectAsync(TenantB);
        await OpenOwnAsync(a, "export");

        var response = await Client.SendAsync(HttpMethod.Post, "/api/me/privacy/requests", b.Token, new OpenRequestRequest("export", null));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Open_export_request_blocks_a_new_one()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var opened = await OpenOwnAsync(subject, "export");
        await ExecAsync("UPDATE patients.data_exports SET created_at = now() - interval '25 hours' WHERE id = @id", ("id", opened.ExportId!.Value));
        await ExecAsync("UPDATE patients.data_subject_requests SET status = 'open' WHERE id = @id", ("id", opened.Id));

        var again = await Client.SendAsync(HttpMethod.Post, "/api/me/privacy/requests", subject.Token, new OpenRequestRequest("export", null));

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    // ---- 7. concurrency ----------------------------------------------------------------------------------------------

    [Fact]
    public async Task Stale_request_version_is_rejected_by_xmin()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var request = await OpenOwnAsync(subject, "correction", "Fix my name.");
        await using var first = Api.Services.CreateAsyncScope();
        await using var second = Api.Services.CreateAsyncScope();
        first.ServiceProvider.GetRequiredService<TenantContext>().TenantId = TenantA;
        second.ServiceProvider.GetRequiredService<TenantContext>().TenantId = TenantA;
        var one = await first.ServiceProvider.GetRequiredService<PatientsDbContext>().DataSubjectRequests.SingleAsync(r => r.Id == request.Id, Ct);
        var two = await second.ServiceProvider.GetRequiredService<PatientsDbContext>().DataSubjectRequests.SingleAsync(r => r.Id == request.Id, Ct);

        one.Status = DataSubjectRequest.Done;
        await first.ServiceProvider.GetRequiredService<PatientsDbContext>().SaveChangesAsync(Ct);
        two.Status = DataSubjectRequest.Rejected;

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.ServiceProvider.GetRequiredService<PatientsDbContext>().SaveChangesAsync(Ct));
        Assert.Equal("done", await ScalarAsync<string>("SELECT status FROM patients.data_subject_requests WHERE id = @id", ("id", request.Id)));
    }

    [Fact]
    public async Task Concurrent_resolve_and_reject_end_with_one_winner_and_409()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var request = await OpenOwnAsync(subject, "correction", "Fix my name.");
        var token = await TokenAsync(TeamRole.Secretary);

        var responses = await Task.WhenAll(
            ResolveAsync(Client, token, request.Id, "Corrected.", null),
            Client.SendAsync(HttpMethod.Post, $"/api/privacy-requests/{request.Id}/reject", token, new RejectRequestRequest("Not needed.")));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responses.Select(r => r.StatusCode).Order());
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @p AND action IN ('privacy_request_resolved', 'privacy_request_rejected')", ("p", subject.PatientId)));
    }

    private sealed class FailingErasureStep : IPatientErasureStep
    {
        public Task EraseAsync(Guid patientId, DateTimeOffset now, DbTransaction transaction, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Step failed on purpose.");
    }

    private sealed class FailingChangeRecorder : IPatientChangeRecorder
    {
        public Task RecordAsync(PatientChangeEntry entry, CancellationToken cancellationToken) => throw new InvalidOperationException("Audit down.");

        public Task RecordAsync(PatientChangeEntry entry, DbTransaction transaction, CancellationToken cancellationToken) => throw new InvalidOperationException("Audit down.");
    }
}
