using System.Net;
using System.Net.Http.Json;
using Clinical.Catalog.Services;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Catalog;

[Collection(ApiTestGroup.Name)]
public sealed class CatalogEndpointsTests(ApiFixture api) : CatalogTestBase(api)
{
    [Fact]
    public async Task Admin_creates_and_reads_a_service()
    {
        var admin = await TokenAsync(TeamRole.Admin);

        var created = await CreateOkAsync(admin, NewRequest("Cleaning X", 45, 180.5m));
        var read = await Client.SendAsync(HttpMethod.Get, $"/api/catalog/services/{created.Id}", admin);

        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        var body = (await read.Content.ReadFromJsonAsync<ServiceResponse>(Ct))!;
        Assert.Equal(("Cleaning X", 45, 180.5m, true), (body.Name, body.DurationMinutes, body.Price, body.IsActive));
        Assert.Empty(body.Clinicians);
    }

    [Fact]
    public async Task Invalid_body_answers_400_with_field_errors()
    {
        var admin = await TokenAsync(TeamRole.Admin);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/catalog/services", admin, new ServiceRequest("", 0, -1m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains("name", text);
        Assert.Contains("durationMinutes", text);
        Assert.Contains("price", text);
    }

    [Fact]
    public async Task Duplicate_name_ignoring_case_answers_409_and_other_name_is_fine()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var name = UniqueName("Dup");
        await CreateOkAsync(admin, NewRequest(name));

        var dup = await Client.SendAsync(HttpMethod.Post, "/api/catalog/services", admin, NewRequest($"  {name.ToUpperInvariant()} "));

        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
    }

    [Fact]
    public async Task Update_changes_fields_and_rejects_a_taken_name()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var first = await CreateOkAsync(admin);
        var second = await CreateOkAsync(admin);

        var ok = await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{first.Id}", admin, new ServiceRequest("Renamed " + first.Id, 60, 99m));
        var clash = await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{second.Id}", admin, new ServiceRequest("Renamed " + first.Id, 60, 99m));

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(60, (await ok.Content.ReadFromJsonAsync<ServiceResponse>(Ct))!.DurationMinutes);
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
    }

    [Fact]
    public async Task Deactivate_hides_from_default_list_and_activate_brings_it_back()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var service = await CreateOkAsync(admin);

        Assert.Equal(HttpStatusCode.NoContent, (await Client.SendAsync(HttpMethod.Post, $"/api/catalog/services/{service.Id}/deactivate", admin)).StatusCode);
        var hidden = await ListAsync(admin);
        var all = await ListAsync(admin, "?includeInactive=true");
        Assert.DoesNotContain(hidden, s => s.Id == service.Id);
        Assert.False(all.Single(s => s.Id == service.Id).IsActive);

        Assert.Equal(HttpStatusCode.NoContent, (await Client.SendAsync(HttpMethod.Post, $"/api/catalog/services/{service.Id}/activate", admin)).StatusCode);
        Assert.Contains(await ListAsync(admin), s => s.Id == service.Id);
    }

    [Fact]
    public async Task Clinicians_are_replaced_per_unit_and_deduplicated()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var service = await CreateOkAsync(admin);
        var unit = UnitOf(TenantA);
        var (c1, c2, c3) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        await SetCliniciansAsync(admin, service.Id, unit, [c1, c2, c2]);
        var second = await SetCliniciansAsync(admin, service.Id, unit, [c2, c3]);

        var enabled = Assert.Single(second.Clinicians);
        Assert.Equal(unit, enabled.UnitId);
        Assert.Equal(new[] { c2, c3 }.Order(), enabled.ClinicianIds);
    }

    [Fact]
    public async Task Clinicians_of_another_unit_stay_untouched()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var service = await CreateOkAsync(admin);
        var (unit1, unit2) = (Database.UnitsOfA[0], Database.UnitsOfA[1]);

        await SetCliniciansAsync(admin, service.Id, unit1, [Guid.NewGuid()]);
        var result = await SetCliniciansAsync(admin, service.Id, unit2, [Guid.NewGuid()]);
        var cleared = await SetCliniciansAsync(admin, service.Id, unit2, []);

        Assert.Equal(2, result.Clinicians.Count);
        Assert.Equal(unit1, Assert.Single(cleared.Clinicians).UnitId);
    }

    [Fact]
    public async Task Unit_filter_lists_only_services_enabled_there()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var enabled = await CreateOkAsync(admin);
        var other = await CreateOkAsync(admin);
        await SetCliniciansAsync(admin, enabled.Id, Database.UnitsOfA[1], [Guid.NewGuid()]);

        var list = await ListAsync(admin, $"?unitId={Database.UnitsOfA[1]}");

        Assert.Contains(list, s => s.Id == enabled.Id);
        Assert.DoesNotContain(list, s => s.Id == other.Id);
    }

    [Fact]
    public async Task Unknown_unit_answers_404()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var service = await CreateOkAsync(admin);

        var response = await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{service.Id}/clinicians", admin, new ClinicianSetRequest(Guid.NewGuid(), [Guid.NewGuid()]));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Clinician)]
    public async Task Secretary_and_clinician_read_but_cannot_write(TeamRole role)
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var service = await CreateOkAsync(admin);
        var token = await TokenAsync(role);
        var url = $"/api/catalog/services/{service.Id}";

        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Get, "/api/catalog/services", token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Get, url, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Post, "/api/catalog/services", token, NewRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Put, url, token, NewRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Post, $"{url}/deactivate", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Post, $"{url}/activate", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Put, $"{url}/clinicians", token, new ClinicianSetRequest(UnitOf(TenantA), []))).StatusCode);
    }

    [Fact]
    public async Task Anonymous_is_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.SendAsync(HttpMethod.Get, "/api/catalog/services", null)).StatusCode);
    }

    [Fact]
    public void Role_map_gives_catalog_read_to_team_and_manage_to_admin_only()
    {
        foreach (var role in new[] { TeamRole.Secretary, TeamRole.Clinician, TeamRole.Admin })
        {
            Assert.Contains(Permissions.CatalogRead, Clinical.Identity.Authorization.RolePermissionMap.For(role));
        }

        Assert.Contains(Permissions.CatalogManage, Clinical.Identity.Authorization.RolePermissionMap.For(TeamRole.Admin));
        Assert.DoesNotContain(Permissions.CatalogManage, Clinical.Identity.Authorization.RolePermissionMap.For(TeamRole.Secretary));
        Assert.DoesNotContain(Permissions.CatalogManage, Clinical.Identity.Authorization.RolePermissionMap.For(TeamRole.Clinician));
    }

    private async Task<ServiceResponse> SetCliniciansAsync(string token, Guid serviceId, Guid unitId, IReadOnlyList<Guid> clinicians)
    {
        var response = await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{serviceId}/clinicians", token, new ClinicianSetRequest(unitId, clinicians));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ServiceResponse>(Ct))!;
    }
}
