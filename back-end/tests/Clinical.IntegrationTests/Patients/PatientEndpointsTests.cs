using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Registry;

namespace Clinical.IntegrationTests.Patients;

[Collection(ApiTestGroup.Name)]
public sealed class PatientEndpointsTests(ApiFixture api) : PatientsTestBase(api)
{
    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Clinician)]
    [InlineData(TeamRole.Admin)]
    public async Task Team_creates_a_patient_and_receives_the_id(TeamRole role)
    {
        var token = await TokenAsync(role);
        var request = AdultRequest();

        var response = await Client.SendAsync(HttpMethod.Post, "/api/patients", token, request);
        var created = await response.Content.ReadFromJsonAsync<PatientResponse>(Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/patients/{created!.Id}", response.Headers.Location!.OriginalString);
        Assert.Equal(TenantA, await ScalarAsync<Guid>("SELECT tenant_id FROM patients.patients WHERE id = @id", ("id", created.Id)));
        Assert.Equal(Database.UnitsOfA[0], created.OriginUnitId);
        Assert.Equal(request.Cpf, created.Cpf);
        Assert.False(created.IsMinor);
    }

    [Fact]
    public async Task Cpf_and_mobile_are_stored_encrypted_not_in_clear()
    {
        var token = await TokenAsync(TeamRole.Secretary);
        var request = AdultRequest();

        var created = await CreateOkAsync(token, request);
        var stored = await ScalarAsync<string>(
            "SELECT encode(cpf_cipher, 'escape') || encode(mobile_cipher, 'escape') || full_name FROM patients.patients WHERE id = @id",
            ("id", created.Id));

        Assert.DoesNotContain(request.Cpf!, stored);
        Assert.DoesNotContain(request.Mobile!, stored);
        Assert.Equal(32, await ScalarAsync<int>("SELECT length(cpf_index) FROM patients.patients WHERE id = @id", ("id", created.Id)));
    }

    [Fact]
    public async Task Get_returns_the_patient_for_the_whole_org_not_only_the_unit()
    {
        var creator = await TokenAsync(TeamRole.Secretary);
        var created = await CreateOkAsync(creator, AdultRequest());
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[1], TeamRole.Clinician));
        var otherUnit = (await Client.LoginOkAsync(email)).AccessToken;

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/patients/{created.Id}", otherUnit);
        var read = await response.Content.ReadFromJsonAsync<PatientResponse>(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(created.Cpf, read!.Cpf);
        Assert.Equal(created.Mobile, read.Mobile);
    }

    [Fact]
    public async Task Duplicate_cpf_in_the_org_answers_409_without_echoing_the_cpf()
    {
        var token = await TokenAsync(TeamRole.Secretary);
        var cpf = NewCpf();
        await CreateOkAsync(token, AdultRequest(cpf: cpf));

        var response = await Client.SendAsync(HttpMethod.Post, "/api/patients", token, AdultRequest("Other Person", cpf));
        var body = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.DoesNotContain(cpf, body);
        Assert.Contains("application/problem+json", response.Content.Headers.ContentType!.ToString());
    }

    [Fact]
    public async Task Same_cpf_in_another_org_is_accepted()
    {
        var cpf = NewCpf();
        await CreateOkAsync(await TokenAsync(TeamRole.Secretary, TenantA), AdultRequest(cpf: cpf));

        var response = await Client.SendAsync(HttpMethod.Post, "/api/patients", await TokenAsync(TeamRole.Secretary, TenantB), AdultRequest(cpf: cpf));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Minor_without_guardian_answers_400()
    {
        var token = await TokenAsync(TeamRole.Secretary);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/patients", token, MinorRequest(null));
        var problem = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(problem.GetProperty("errors").TryGetProperty("guardianPatientId", out _));
    }

    [Fact]
    public async Task Minor_with_guardian_is_created_with_a_pending_document_link()
    {
        var token = await TokenAsync(TeamRole.Secretary);
        var guardian = await CreateOkAsync(token, AdultRequest("Ana Souza"));

        var minor = await CreateOkAsync(token, MinorRequest(guardian.Id));

        Assert.True(minor.IsMinor);
        var link = Assert.Single(minor.Guardians);
        Assert.Equal(guardian.Id, link.GuardianPatientId);
        Assert.Equal("pending_document", link.Status);
    }

    [Theory]
    [InlineData("cpf", "123")]
    [InlineData("cpf", "529.982.247-24")]
    [InlineData("fullName", "")]
    [InlineData("mobile", "abc")]
    [InlineData("email", "not-an-email")]
    [InlineData("birthDate", "2999-01-01")]
    public async Task Invalid_field_answers_400_with_error_per_field(string field, string value)
    {
        var token = await TokenAsync(TeamRole.Secretary);
        var body = System.Text.Json.JsonSerializer.SerializeToElement(AdultRequest(), System.Text.Json.JsonSerializerOptions.Web);
        var payload = body.EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value);
        payload[field] = value;

        var response = await Client.SendAsync(HttpMethod.Post, "/api/patients", token, payload);
        var problem = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), $"no error for {field}");
    }

    [Fact]
    public async Task Team_edits_a_patient_but_not_the_cpf_through_put()
    {
        var token = await TokenAsync(TeamRole.Clinician);
        var created = await CreateOkAsync(token, AdultRequest());
        var update = new PatientUpdateRequest("Maria Souza Lima", "Mari", created.BirthDate, "new@example.test", NewMobile(), null);

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/patients/{created.Id}", token, update);
        var read = await (await Client.SendAsync(HttpMethod.Get, $"/api/patients/{created.Id}", token)).Content.ReadFromJsonAsync<PatientResponse>(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Maria Souza Lima", read!.FullName);
        Assert.Equal("Mari", read.SocialName);
        Assert.Equal(update.Mobile, read.Mobile);
        Assert.Equal(created.Cpf, read.Cpf);
        Assert.Equal(1L, await ScalarAsync<long>(
            "SELECT count(*) FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'updated' AND changed_fields LIKE '%full_name%'",
            ("id", created.Id)));
    }

    [Fact]
    public async Task Cpf_change_by_secretary_works_and_is_audited_without_the_value()
    {
        var token = await TokenAsync(TeamRole.Secretary);
        var created = await CreateOkAsync(token, AdultRequest());
        var newCpf = NewCpf();

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/patients/{created.Id}/document", token, new DocumentChangeRequest(newCpf));
        var read = await (await Client.SendAsync(HttpMethod.Get, $"/api/patients/{created.Id}", token)).Content.ReadFromJsonAsync<PatientResponse>(Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(newCpf, read!.Cpf);
        var audit = await ScalarAsync<string>(
            "SELECT string_agg(action || ':' || coalesce(changed_fields, '') || ':' || user_id::text, ',') FROM audit.patient_changed_events WHERE patient_id = @id AND action = 'document_changed'",
            ("id", created.Id));
        Assert.DoesNotContain(newCpf, audit);
        Assert.DoesNotContain(created.Cpf, audit);
        Assert.Contains("document_changed", audit);
    }

    [Fact]
    public async Task Cpf_change_to_a_cpf_already_in_the_org_answers_409()
    {
        var token = await TokenAsync(TeamRole.Admin);
        var first = await CreateOkAsync(token, AdultRequest());
        var second = await CreateOkAsync(token, AdultRequest());

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/patients/{second.Id}/document", token, new DocumentChangeRequest(first.Cpf));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Clinician_cannot_change_cpf_and_the_denial_is_audited()
    {
        var created = await CreateOkAsync(await TokenAsync(TeamRole.Secretary), AdultRequest());
        var token = await TokenAsync(TeamRole.Clinician);

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/patients/{created.Id}/document", token, new DocumentChangeRequest(NewCpf()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE permission = 'patients.change-document'") >= 1);
    }

    [Fact]
    public async Task Patient_user_and_anonymous_are_rejected()
    {
        var (_, email) = await NewUserAsync();
        var patientToken = (await Client.LoginOkAsync(email)).AccessToken;

        var anonymous = await Client.SendAsync(HttpMethod.Get, "/api/patients?q=a", null);
        var patient = await Client.SendAsync(HttpMethod.Get, "/api/patients?q=a", patientToken);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Contains(patient.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized });
    }

    [Fact]
    public async Task Unknown_id_answers_404()
    {
        var token = await TokenAsync(TeamRole.Secretary);

        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, $"/api/patients/{Guid.NewGuid()}", token)).StatusCode);
    }
}
