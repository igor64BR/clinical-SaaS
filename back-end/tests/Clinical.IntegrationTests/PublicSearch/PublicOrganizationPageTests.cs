using System.Net;
using System.Net.Http.Json;
using Clinical.IntegrationTests.Support;
using Clinical.PublicSearch.Pages;

namespace Clinical.IntegrationTests.PublicSearch;

[Collection(ApiTestGroup.Name)]
public sealed class PublicOrganizationPageTests(ApiFixture api) : ApiTestBase(api)
{
    private async Task<(Guid TenantId, string Slug)> NewOrganizationAsync(string status = "active")
    {
        var tenantId = Guid.NewGuid();
        var slug = $"clinica-{tenantId:N}"[..30];
        await ScalarAsync<Guid>(
            "INSERT INTO organizations.tenants (id, name, legal_name, slug, status, created_at) VALUES (@id, @name, 'Razao Social LTDA', @slug, @status, now()) RETURNING id",
            ("id", tenantId), ("name", $"Sorriso {slug}"), ("slug", slug), ("status", status));
        return (tenantId, slug);
    }

    private Task<Guid> NewUnitAsync(Guid tenantId, string name, bool active = true) =>
        ScalarAsync<Guid>(
            """
            INSERT INTO organizations.units (id, tenant_id, name, is_active, cep, street, number, complement, district, city, state, phone, time_zone, specialty, created_at)
            VALUES (gen_random_uuid(), @tenant, @name, @active, '29101010', 'Av. Champagnat', '100', 'Sala 3', 'Centro', 'Vila Velha', 'ES', '+5527999990000', 'America/Sao_Paulo', 'dentistry', now())
            RETURNING id
            """,
            ("tenant", tenantId), ("name", name), ("active", active));

    private Task<Guid> NewServiceAsync(Guid tenantId, string name, bool active = true) =>
        ScalarAsync<Guid>(
            """
            INSERT INTO catalog.services (id, tenant_id, name, name_key, duration_minutes, price, is_active, created_at)
            VALUES (gen_random_uuid(), @tenant, @name, lower(@name), 30, 150, @active, now())
            RETURNING id
            """,
            ("tenant", tenantId), ("name", name), ("active", active));

    [Fact]
    public async Task Anonymous_reads_active_units_and_services_of_the_slug()
    {
        var (tenantId, slug) = await NewOrganizationAsync();
        await NewUnitAsync(tenantId, "Unidade Centro");
        await NewUnitAsync(tenantId, "Unidade Fechada", active: false);
        await NewServiceAsync(tenantId, "Limpeza");
        await NewServiceAsync(tenantId, "Antigo", active: false);

        var response = await Client.GetAsync($"/api/public/organizations/{slug}", Ct);
        var page = await response.Content.ReadFromJsonAsync<PublicOrganizationPageResponse>(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(slug, page!.Slug);
        var unit = Assert.Single(page.Units);
        Assert.Equal("Unidade Centro", unit.Name);
        Assert.Equal("Vila Velha", unit.City);
        Assert.Equal("+5527999990000", unit.Phone);
        var service = Assert.Single(page.Services);
        Assert.Equal("Limpeza", service.Name);
        Assert.Equal(30, service.DurationMinutes);
        Assert.NotNull(response.Headers.CacheControl);
        Assert.True(response.Headers.CacheControl!.Public);
    }

    [Fact]
    public async Task Response_carries_only_public_fields()
    {
        var (tenantId, slug) = await NewOrganizationAsync();
        await NewUnitAsync(tenantId, "Unidade Centro");
        await NewServiceAsync(tenantId, "Limpeza");

        var json = await Client.GetStringAsync($"/api/public/organizations/{slug}", Ct);

        Assert.DoesNotContain("tenantId", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("legalName", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cnpj", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("price", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(tenantId.ToString(), json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Tenant_A_page_never_shows_data_of_tenant_B()
    {
        var (tenantA, slugA) = await NewOrganizationAsync();
        var (tenantB, slugB) = await NewOrganizationAsync();
        await NewUnitAsync(tenantA, "Unidade A");
        await NewServiceAsync(tenantA, "Servico A");
        await NewUnitAsync(tenantB, "Unidade B");
        await NewServiceAsync(tenantB, "Servico B");

        var pageA = await Client.GetFromJsonAsync<PublicOrganizationPageResponse>($"/api/public/organizations/{slugA}", Ct);
        var pageB = await Client.GetFromJsonAsync<PublicOrganizationPageResponse>($"/api/public/organizations/{slugB}", Ct);

        Assert.Equal(["Unidade A"], pageA!.Units.Select(unit => unit.Name));
        Assert.Equal(["Servico A"], pageA.Services.Select(service => service.Name));
        Assert.Equal(["Unidade B"], pageB!.Units.Select(unit => unit.Name));
        Assert.Equal(["Servico B"], pageB.Services.Select(service => service.Name));
    }

    [Fact]
    public async Task Unknown_slug_answers_404()
    {
        var response = await Client.GetAsync("/api/public/organizations/does-not-exist", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Suspended_organization_answers_404()
    {
        var (tenantId, slug) = await NewOrganizationAsync("suspended");
        await NewUnitAsync(tenantId, "Unidade Centro");

        var response = await Client.GetAsync($"/api/public/organizations/{slug}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
