using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.MedicalRecords.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Clinical.IntegrationTests.MedicalRecords;

/// <summary>RN-22: without an active professional registry a clinician reads own history but writes nothing clinical.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class ProfessionalRegistryGateTests(ApiFixture api) : MedicalRecordsTestBase(api)
{
    private static readonly string[] WritePermissions = [Permissions.MedicalRecordsWrite, Permissions.DentistryWrite];

    private Task SetStatusAsync(Scene scene, string status) =>
        IdentityTestData.SetRegistryAsync(Database, scene.Tenant, scene.Clinician.UserId, status);

    private async Task AssertBlockedAsync(HttpResponseMessage response, Guid user)
    {
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>(Ct);
        Assert.Equal("professional_registry_inactive", problem!["code"].GetString());
        Assert.Equal(1, await ScalarAsync<long>(
            "SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u AND permission = 'professional_registry_inactive'",
            ("u", user)));
    }

    [Theory]
    [InlineData("pending")]
    [InlineData("inactive")]
    public async Task Medical_record_writes_are_blocked_and_audited_once(string status)
    {
        var (scene, _) = await NewScopedSceneAsync();
        await SetStatusAsync(scene, status);
        var token = scene.Clinician.Token;
        var evolution = await PostJsonAsync(token, Url(scene, "/evolutions"), new { text = "Blocked." });

        await AssertBlockedAsync(evolution, scene.Clinician.UserId);

        Assert.Equal(HttpStatusCode.Forbidden, (await PostJsonAsync(token, Url(scene, "/anamnesis"), new { answers = ValidAnswers })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostJsonAsync(token, Url(scene, $"/evolutions/{Guid.NewGuid()}/addenda"), new { reason = "x", text = "y" })).StatusCode);
        Assert.Equal(0, await ScalarAsync<long>("SELECT count(*) FROM medical_records.evolutions WHERE author_user_id = @u", ("u", scene.Clinician.UserId)));
    }

    [Fact]
    public async Task Dentistry_writes_are_blocked_when_the_registry_is_not_active()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await SetStatusAsync(scene, "inactive");
        var token = scene.Clinician.Token;
        var odontogram = $"/api/dentistry/patients/{scene.PatientId}/odontogram";

        await AssertBlockedAsync(await PostJsonAsync(token, $"{odontogram}/entries", new { }), scene.Clinician.UserId);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostJsonAsync(token, $"{odontogram}/entries/{Guid.NewGuid()}/void", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Put, $"{odontogram}/draft", token, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Delete, $"{odontogram}/draft", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostJsonAsync(token, $"/api/dentistry/patients/{scene.PatientId}/treatment-plans", new { })).StatusCode);
    }

    [Fact]
    public async Task Reads_stay_open_for_an_inactive_registry()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await EvolutionOkAsync(scene.Clinician.Token, scene);
        await SetStatusAsync(scene, "inactive");
        var token = scene.Clinician.Token;

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(token, Url(scene))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(token, Url(scene, "/evolutions"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(token, $"/api/dentistry/patients/{scene.PatientId}/odontogram")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(token, $"/api/dentistry/patients/{scene.PatientId}/treatment-plans")).StatusCode);
    }

    [Fact]
    public async Task Writing_works_again_after_the_admin_validates()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await SetStatusAsync(scene, "pending");
        Assert.Equal(HttpStatusCode.Forbidden, (await PostJsonAsync(scene.Clinician.Token, Url(scene, "/evolutions"), new { text = "No." })).StatusCode);

        (await Client.SendAsync(HttpMethod.Put, $"/api/professional-registries/{scene.Clinician.UserId}", scene.Admin.Token, new { number = "12345", uf = "ES" })).EnsureSuccessStatusCode();
        (await Client.SendAsync(HttpMethod.Post, $"/api/professional-registries/{scene.Clinician.UserId}/validate", scene.Admin.Token)).EnsureSuccessStatusCode();

        await EvolutionOkAsync(scene.Clinician.Token, scene);
    }

    [Fact]
    public async Task Registry_of_another_tenant_does_not_open_the_gate()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await IdentityTestData.SetRegistryAsync(Database, scene.Tenant, scene.Clinician.UserId, "inactive");
        await IdentityTestData.SetRegistryAsync(Database, TenantB, scene.Clinician.UserId, "active");

        Assert.Equal(HttpStatusCode.Forbidden, (await PostJsonAsync(scene.Clinician.Token, Url(scene, "/evolutions"), new { text = "No." })).StatusCode);
    }

    [Fact]
    public void Every_clinical_write_route_requires_an_active_registry()
    {
        var writes = Api.Services.GetServices<EndpointDataSource>().SelectMany(source => source.Endpoints).OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.OfType<IAuthorizeData>().Any(data => WritePermissions.Any(p => data.Policy == PermissionEndpointExtensions.PolicyPrefix + p)))
            .Where(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Any(method => !HttpMethods.IsGet(method)))
            .ToList();

        Assert.True(writes.Count >= 10);
        Assert.Empty(writes.Where(endpoint => endpoint.Metadata.GetMetadata<RequiresActiveProfessionalRegistryMetadata>() is null).Select(endpoint => endpoint.RoutePattern.RawText));
    }
}
