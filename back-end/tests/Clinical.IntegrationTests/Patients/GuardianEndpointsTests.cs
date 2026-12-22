using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Registry;

namespace Clinical.IntegrationTests.Patients;

[Collection(ApiTestGroup.Name)]
public sealed class GuardianEndpointsTests(ApiFixture api) : PatientsTestBase(api)
{
    private async Task<(string Token, PatientResponse Minor, PatientResponse Guardian)> MinorWithGuardianAsync(TeamRole role = TeamRole.Secretary)
    {
        var token = await TokenAsync(role);
        var guardian = await CreateOkAsync(token, AdultRequest("Guardian Adult"));
        var minor = await CreateOkAsync(token, MinorRequest(guardian.Id));
        return (token, minor, guardian);
    }

    private async Task<PatientResponse> ReadAsync(string token, Guid id) =>
        (await (await Client.SendAsync(HttpMethod.Get, $"/api/patients/{id}", token)).Content.ReadFromJsonAsync<PatientResponse>(Ct))!;

    [Fact]
    public async Task Team_links_a_second_guardian_as_pending_document()
    {
        var (token, minor, _) = await MinorWithGuardianAsync(TeamRole.Clinician);
        var second = await CreateOkAsync(token, AdultRequest("Second Guardian"));

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians", token, new GuardianRequest(second.Id));
        var link = await response.Content.ReadFromJsonAsync<GuardianshipResponse>(Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("pending_document", link!.Status);
        Assert.Equal(2, (await ReadAsync(token, minor.Id)).Guardians.Count);
    }

    [Fact]
    public async Task Linking_twice_answers_409_and_self_or_minor_guardian_answers_400()
    {
        var (token, minor, guardian) = await MinorWithGuardianAsync();
        var otherMinor = await CreateOkAsync(token, MinorRequest(guardian.Id));

        var twice = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians", token, new GuardianRequest(guardian.Id));
        var self = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians", token, new GuardianRequest(minor.Id));
        var underage = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians", token, new GuardianRequest(otherMinor.Id));

        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, underage.StatusCode);
    }

    [Fact]
    public async Task Secretary_verifies_the_document_and_the_link_becomes_verified()
    {
        var (token, minor, guardian) = await MinorWithGuardianAsync();

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians/{guardian.Id}/verify", token);
        var link = Assert.Single((await ReadAsync(token, minor.Id)).Guardians);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("verified", link.Status);
        Assert.NotNull(link.VerifiedAt);
    }

    [Fact]
    public async Task Clinician_cannot_verify_the_guardian_document()
    {
        var (_, minor, guardian) = await MinorWithGuardianAsync();
        var clinician = await TokenAsync(TeamRole.Clinician);

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians/{guardian.Id}/verify", clinician);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Removing_one_of_two_guardians_works_but_the_last_one_of_a_minor_is_refused()
    {
        var (token, minor, guardian) = await MinorWithGuardianAsync();
        var second = await CreateOkAsync(token, AdultRequest("Second Guardian"));
        await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians", token, new GuardianRequest(second.Id));

        var first = await Client.SendAsync(HttpMethod.Delete, $"/api/patients/{minor.Id}/guardians/{guardian.Id}", token);
        var last = await Client.SendAsync(HttpMethod.Delete, $"/api/patients/{minor.Id}/guardians/{second.Id}", token);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, last.StatusCode);
        Assert.Equal([second.Id], (await ReadAsync(token, minor.Id)).Guardians.Select(link => link.GuardianPatientId));
    }

    [Fact]
    public async Task Guardian_of_another_org_is_rejected_with_404_on_create_and_link()
    {
        var token = await TokenAsync(TeamRole.Secretary, TenantA);
        var foreign = await CreateOkAsync(await TokenAsync(TeamRole.Secretary, TenantB), AdultRequest("Foreign Guardian"));
        var adultA = await CreateOkAsync(token, AdultRequest());
        var (_, minor, _) = await MinorWithGuardianAsync();

        var onCreate = await Client.SendAsync(HttpMethod.Post, "/api/patients", token, MinorRequest(foreign.Id));
        var onLink = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians", token, new GuardianRequest(foreign.Id));

        Assert.Equal(HttpStatusCode.NotFound, onCreate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, onLink.StatusCode);
        Assert.NotEqual(Guid.Empty, adultA.Id);
    }

    [Fact]
    public async Task Guardian_changes_are_audited_by_id_only()
    {
        var (token, minor, guardian) = await MinorWithGuardianAsync();
        await Client.SendAsync(HttpMethod.Post, $"/api/patients/{minor.Id}/guardians/{guardian.Id}/verify", token);

        var actions = await ScalarAsync<string>(
            "SELECT string_agg(action, ',' ORDER BY action) FROM audit.patient_changed_events WHERE patient_id = @id",
            ("id", minor.Id));

        Assert.Contains("guardian_verified", actions);
        Assert.Contains("created", actions);
    }
}
