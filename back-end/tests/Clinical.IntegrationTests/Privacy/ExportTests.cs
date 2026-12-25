using System.Net;
using System.Text.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Privacy;

namespace Clinical.IntegrationTests.Privacy;

/// <summary>System generated, encrypted export (task 3.2).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class ExportTests(ApiFixture api) : PrivacyTestBase(api)
{
    private const string Secret = "Secret evolution text of the subject";

    private async Task<(Subject Subject, PrivacyRequestResponse Request)> ExportedAsync(Guid tenant)
    {
        var subject = await NewLinkedSubjectAsync(tenant);
        await InsertEvolutionAsync(tenant, subject.PatientId, Secret);
        var appointment = await InsertAppointmentAsync(tenant, subject.PatientId, DateTimeOffset.UtcNow.AddDays(-3), "Completed");
        await InsertChargeAsync(tenant, subject.PatientId, appointment, 15000);
        return (subject, await OpenOwnAsync(subject, "export"));
    }

    [Fact]
    public async Task Export_request_is_done_by_the_system_with_a_file_that_expires_in_7_days()
    {
        var (_, request) = await ExportedAsync(TenantA);

        Assert.Equal("done", request.Status);
        Assert.NotNull(request.ExportId);
        Assert.Null(await ScalarOrNullAsync("SELECT resolved_by FROM patients.data_subject_requests WHERE id = @id", request.Id));
        Assert.InRange((request.ExportExpiresAt!.Value - request.OpenedAt).TotalDays, 6.99, 7.01);
    }

    [Fact]
    public async Task Subject_downloads_the_whole_record_and_the_download_is_audited()
    {
        var (subject, request) = await ExportedAsync(TenantA);

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{request.ExportId}", subject.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(Ct);
        using var json = JsonDocument.Parse(body);
        var data = json.RootElement.GetProperty("data");
        Assert.Equal("Titular Teste", json.RootElement.GetProperty("patient").GetProperty("fullName").GetString());
        Assert.Contains(Secret, body);
        Assert.Equal(Secret, data.GetProperty("medical_record").GetProperty("evolutions")[0].GetProperty("text").GetString());
        Assert.Equal(1, data.GetProperty("appointments").GetArrayLength());
        Assert.Equal(15000, data.GetProperty("payments")[0].GetProperty("amountCents").GetInt64());
        Assert.True(data.TryGetProperty("dentistry", out _));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.clinical_access_events WHERE patient_id = @id AND resource = 'data-export-download' AND user_id = @u", ("id", subject.PatientId), ("u", subject.UserId)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.clinical_access_events WHERE patient_id = @id AND resource = 'data-export'", ("id", subject.PatientId)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM patients.data_exports WHERE id = @id AND downloaded_at IS NOT NULL", ("id", request.ExportId!.Value)));
    }

    [Fact]
    public async Task Stored_file_is_encrypted()
    {
        var (_, request) = await ExportedAsync(TenantA);

        var payload = await ScalarAsync<byte[]>("SELECT payload FROM patients.data_exports WHERE id = @id", ("id", request.ExportId!.Value));

        Assert.NotEmpty(payload);
        Assert.DoesNotContain(Secret, System.Text.Encoding.UTF8.GetString(payload));
        Assert.DoesNotContain("Titular Teste", System.Text.Encoding.UTF8.GetString(payload));
    }

    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Admin)]
    [InlineData(TeamRole.Clinician)]
    public async Task Staff_cannot_download_the_content_and_the_denial_is_audited(TeamRole role)
    {
        var (_, request) = await ExportedAsync(TenantA);
        var token = await TokenAsync(role);

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{request.ExportId}", token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain(Secret, await response.Content.ReadAsStringAsync(Ct));
        Assert.True(await ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE permission = 'privacy.self' AND route LIKE '%exports%'") >= 1);
    }

    [Fact]
    public async Task Staff_sees_the_status_of_the_export_but_never_its_content()
    {
        var (_, request) = await ExportedAsync(TenantA);

        var response = await Client.SendAsync(HttpMethod.Get, "/api/privacy-requests?status=done&pageSize=50", await TokenAsync(TeamRole.Secretary));

        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains(request.ExportId!.Value.ToString(), body);
        Assert.DoesNotContain(Secret, body);
    }

    [Fact]
    public async Task Another_subject_or_another_org_cannot_download()
    {
        var (_, request) = await ExportedAsync(TenantA);
        var neighbour = await NewLinkedSubjectAsync(TenantA);
        var foreign = await NewLinkedSubjectAsync(TenantB);

        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{request.ExportId}", neighbour.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{request.ExportId}", foreign.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{request.ExportId}?patientId={request.PatientId}", foreign.Token)).StatusCode);
    }

    [Fact]
    public async Task Expired_file_answers_410_and_the_content_is_purged()
    {
        var (subject, request) = await ExportedAsync(TenantA);
        await ExecAsync("UPDATE patients.data_exports SET expires_at = now() - interval '1 minute' WHERE id = @id", ("id", request.ExportId!.Value));

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{request.ExportId}", subject.Token);

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
        Assert.Equal(0, await ScalarAsync<int>("SELECT length(payload) FROM patients.data_exports WHERE id = @id", ("id", request.ExportId.Value)));
    }

    [Fact]
    public async Task Export_opened_at_the_desk_is_generated_by_the_system_and_downloaded_by_the_subject()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        await InsertEvolutionAsync(TenantA, subject.PatientId, Secret);

        var created = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{subject.PatientId}/privacy-requests", await TokenAsync(TeamRole.Secretary), new OpenRequestRequest("export", null));
        var request = await ReadAsync<PrivacyRequestResponse>(created);
        var download = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{request.ExportId}", subject.Token);

        Assert.DoesNotContain(Secret, await created.Content.ReadAsStringAsync(Ct));
        Assert.Contains(Secret, await download.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Subject_downloads_the_same_content_as_a_readable_pdf_and_the_download_is_audited()
    {
        var (subject, request) = await ExportedAsync(TenantA);

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{request.ExportId}?format=pdf", subject.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.EndsWith(".pdf", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        var bytes = await response.Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        if (Environment.GetEnvironmentVariable("EXPORT_PDF_SAMPLE") is { Length: > 0 } sample)
        {
            await File.WriteAllBytesAsync(sample, bytes, Ct);
        }

        var text = PdfText(bytes);
        Assert.Contains("Exportação de dados pessoais", text);
        Assert.Contains("Titular Teste", text);
        Assert.Contains("Prontuário", text);
        Assert.Contains(Secret, text);
        Assert.Contains("Consultas", text);
        Assert.Contains("Pagamentos", text);
        Assert.Contains("15000", text);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.clinical_access_events WHERE patient_id = @id AND resource = 'data-export-download'", ("id", subject.PatientId)));
    }

    [Fact]
    public async Task Unknown_format_is_rejected()
    {
        var (subject, request) = await ExportedAsync(TenantA);

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{request.ExportId}?format=docx", subject.Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM patients.data_exports WHERE id = @id AND downloaded_at IS NOT NULL", ("id", request.ExportId!.Value)));
    }

    [Fact]
    public async Task Pdf_is_isolated_between_subjects_and_orgs_and_staff_cannot_get_it()
    {
        var (_, request) = await ExportedAsync(TenantA);
        var neighbour = await NewLinkedSubjectAsync(TenantA);
        var foreign = await NewLinkedSubjectAsync(TenantB);
        var url = $"/api/me/privacy/exports/{request.ExportId}?format=pdf";

        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, url, neighbour.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, url, foreign.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, url, await TokenAsync(TeamRole.Secretary))).StatusCode);
    }

    [Fact]
    public async Task Expired_pdf_answers_410()
    {
        var (subject, request) = await ExportedAsync(TenantA);
        await ExecAsync("UPDATE patients.data_exports SET expires_at = now() - interval '1 minute' WHERE id = @id", ("id", request.ExportId!.Value));

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/me/privacy/exports/{request.ExportId}?format=pdf", subject.Token);

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
    }

    private static string PdfText(byte[] bytes)
    {
        using var pdf = UglyToad.PdfPig.PdfDocument.Open(bytes);
        return string.Join("\n", pdf.GetPages().Select(page => string.Join(" ", page.GetWords().Select(word => word.Text))));
    }

    private async Task<object?> ScalarOrNullAsync(string sql, Guid id)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new Npgsql.NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        var value = await command.ExecuteScalarAsync(Ct);
        return value is DBNull ? null : value;
    }
}
