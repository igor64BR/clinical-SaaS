using System.Net;
using Clinical.Dentistry;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Dentistry;

[Collection(ApiTestGroup.Name)]
public sealed class ProcedureCatalogTests(ApiFixture api) : DentistryTestBase(api)
{
    private const string CatalogUrl = "/api/dentistry/procedures";

    [Fact]
    public async Task Admin_creates_edits_and_deactivates_and_both_roles_read()
    {
        var scene = await NewSceneAsync();
        var created = await CreateProcedureOkAsync(scene.Admin, "rest-1f", 180m);

        var edited = await ReadAsync<ProcedureResponse>(await Client.SendAsync(HttpMethod.Put, $"{CatalogUrl}/{created.Id}", scene.Admin.Token, new { name = "Restoration 1 face", defaultPrice = 200m, serviceId = scene.ServiceId }));
        var asClinician = await ReadAsync<List<ProcedureResponse>>(await GetAsync(scene.Clinician.Token, CatalogUrl));
        var asAdmin = await ReadAsync<List<ProcedureResponse>>(await GetAsync(scene.Admin.Token, CatalogUrl));
        (await Client.SendAsync(HttpMethod.Put, $"{CatalogUrl}/{created.Id}", scene.Admin.Token, new { name = edited.Name, defaultPrice = edited.DefaultPrice, active = false })).EnsureSuccessStatusCode();
        var hidden = await ReadAsync<List<ProcedureResponse>>(await GetAsync(scene.Clinician.Token, CatalogUrl));
        var all = await ReadAsync<List<ProcedureResponse>>(await GetAsync(scene.Clinician.Token, $"{CatalogUrl}?includeInactive=true"));

        Assert.Equal(("REST-1F", 200m, scene.ServiceId), (created.Code, edited.DefaultPrice, edited.ServiceId));
        Assert.Contains(created.Id, asClinician.Select(p => p.Id));
        Assert.Contains(created.Id, asAdmin.Select(p => p.Id));
        Assert.DoesNotContain(created.Id, hidden.Select(p => p.Id));
        Assert.Contains(all, p => p.Id == created.Id && !p.Active);
    }

    [Fact]
    public async Task Duplicate_code_in_the_unit_is_a_409()
    {
        var scene = await NewSceneAsync();
        var code = $"DUP-{Guid.NewGuid():N}"[..14];
        await CreateProcedureOkAsync(scene.Admin, code);

        var again = await Client.SendAsync(HttpMethod.Post, CatalogUrl, scene.Admin.Token, new { code = code.ToLowerInvariant(), name = "Other", defaultPrice = 1m });

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Theory]
    [InlineData("", "Name", 10, "code")]
    [InlineData("A B", "Name", 10, "code")]
    [InlineData("OK-1", "", 10, "name")]
    [InlineData("OK-2", "Name", -1, "defaultPrice")]
    public async Task Invalid_fields_are_a_400_with_the_field(string code, string name, int price, string field)
    {
        var scene = await NewSceneAsync();

        var response = await Client.SendAsync(HttpMethod.Post, CatalogUrl, scene.Admin.Token, new { code, name, defaultPrice = price });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_service_is_a_400()
    {
        var scene = await NewSceneAsync();

        var response = await Client.SendAsync(HttpMethod.Post, CatalogUrl, scene.Admin.Token, new { code = "SVC-X", name = "n", defaultPrice = 1m, serviceId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("serviceId", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Catalog_is_per_unit_a_colleague_of_another_unit_does_not_see_it()
    {
        var scene = await NewSceneAsync();
        var created = await CreateProcedureOkAsync(scene.Admin);
        var otherUnit = Database.UnitsOfA[1];
        var (_, email) = await NewUserAsync(false, (TenantA, otherUnit, Clinical.Identity.Contracts.TeamRole.Clinician));
        var token = (await Client.LoginOkAsync(email)).AccessToken;

        var list = await ReadAsync<List<ProcedureResponse>>(await GetAsync(token, CatalogUrl));

        Assert.DoesNotContain(created.Id, list.Select(p => p.Id));
    }
}
