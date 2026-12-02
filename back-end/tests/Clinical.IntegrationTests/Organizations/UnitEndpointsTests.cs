using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Organizations.Units;

namespace Clinical.IntegrationTests.Organizations;

[Collection(ApiTestGroup.Name)]
public sealed class UnitEndpointsTests(ApiFixture api) : ApiTestBase(api)
{
    private static UnitRequest Valid(string name = "Clinica Centro") =>
        new(name, "01310-100", "Av. Paulista", "1000", "Sala 2", "Bela Vista", "Sao Paulo", "SP", -23.56, -46.65, "+551133334444", "+5511987654321", "America/Sao_Paulo", "dentistry");

    private async Task<string> TokenAsync(TeamRole role, Guid? tenant = null, Guid? unit = null)
    {
        var tenantId = tenant ?? TenantA;
        var (_, email) = await NewUserAsync(false, (tenantId, unit ?? (tenantId == TenantA ? Database.UnitsOfA[0] : Database.UnitsOfB[0]), role));
        return (await Client.LoginOkAsync(email)).AccessToken;
    }

    [Fact]
    public async Task Admin_creates_a_unit_in_the_tenant_of_the_token()
    {
        var token = await TokenAsync(TeamRole.Admin);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/units", token, Valid());
        var created = await response.Content.ReadFromJsonAsync<UnitResponse>(Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/units/{created!.Id}", response.Headers.Location!.OriginalString);
        Assert.Equal("01310100", created.Cep);
        Assert.True(created.IsActive);
        Assert.Equal(TenantA, await ScalarAsync<Guid>("SELECT tenant_id FROM organizations.units WHERE id = @id", ("id", created.Id)));
    }

    [Fact]
    public async Task Tenant_in_the_body_is_ignored()
    {
        var token = await TokenAsync(TeamRole.Admin);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/units", token, new { tenantId = TenantB, name = "x" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var ok = await Client.SendAsync(HttpMethod.Post, "/api/units", token, Valid("With extra") with { });
        var created = await ok.Content.ReadFromJsonAsync<UnitResponse>(Ct);
        Assert.Equal(TenantA, await ScalarAsync<Guid>("SELECT tenant_id FROM organizations.units WHERE id = @id", ("id", created!.Id)));
    }

    [Theory]
    [InlineData("timeZone", "Mars/Olympus")]
    [InlineData("state", "XX")]
    [InlineData("phone", "11987654321")]
    [InlineData("whatsApp", "+55 (11) 98765-4321")]
    [InlineData("cep", "123")]
    [InlineData("name", "")]
    [InlineData("specialty", "cardiology")]
    public async Task Invalid_field_answers_400_with_error_per_field(string field, string value)
    {
        var token = await TokenAsync(TeamRole.Admin);
        var body = System.Text.Json.JsonSerializer.SerializeToElement(Valid(), System.Text.Json.JsonSerializerOptions.Web);
        var payload = body.EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value);
        payload[field] = value;

        var response = await Client.SendAsync(HttpMethod.Post, "/api/units", token, payload);
        var problem = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), $"no error for {field}");
    }

    [Fact]
    public async Task Admin_updates_and_deactivates_without_deleting()
    {
        var token = await TokenAsync(TeamRole.Admin);
        var created = await (await Client.SendAsync(HttpMethod.Post, "/api/units", token, Valid("Before"))).Content.ReadFromJsonAsync<UnitResponse>(Ct);

        var update = await Client.SendAsync(HttpMethod.Put, $"/api/units/{created!.Id}", token, Valid("After"));
        var deactivate = await Client.SendAsync(HttpMethod.Post, $"/api/units/{created.Id}/deactivate", token);
        var read = await (await Client.SendAsync(HttpMethod.Get, $"/api/units/{created.Id}", token)).Content.ReadFromJsonAsync<UnitResponse>(Ct);

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);
        Assert.Equal("After", read!.Name);
        Assert.False(read.IsActive);
    }

    [Fact]
    public async Task Admin_lists_every_unit_of_the_org()
    {
        var token = await TokenAsync(TeamRole.Admin);

        var units = await (await Client.SendAsync(HttpMethod.Get, "/api/units", token)).Content.ReadFromJsonAsync<List<UnitResponse>>(Ct);

        Assert.All(Database.UnitsOfA, id => Assert.Contains(units!, unit => unit.Id == id));
    }

    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Clinician)]
    public async Task Secretary_and_clinician_read_only_units_where_they_have_membership(TeamRole role)
    {
        var token = await TokenAsync(role, TenantA, Database.UnitsOfA[0]);

        var response = await Client.SendAsync(HttpMethod.Get, "/api/units", token);
        var units = await response.Content.ReadFromJsonAsync<List<UnitResponse>>(Ct);
        var other = await Client.SendAsync(HttpMethod.Get, $"/api/units/{Database.UnitsOfA[1]}", token);

        Assert.Equal([Database.UnitsOfA[0]], units!.Select(unit => unit.Id));
        Assert.Equal(HttpStatusCode.NotFound, other.StatusCode);
    }

    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Clinician)]
    public async Task Writes_by_secretary_and_clinician_are_403_and_audited(TeamRole role)
    {
        var token = await TokenAsync(role);
        var id = Database.UnitsOfA[0];

        var statuses = new[]
        {
            (await Client.SendAsync(HttpMethod.Post, "/api/units", token, Valid())).StatusCode,
            (await Client.SendAsync(HttpMethod.Put, $"/api/units/{id}", token, Valid())).StatusCode,
            (await Client.SendAsync(HttpMethod.Post, $"/api/units/{id}/deactivate", token)).StatusCode,
        };

        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.Forbidden, status));
        Assert.True(await ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE permission = 'units.manage' AND method = 'PUT' AND route = '/api/units/{id:guid}'") >= 1);
    }

    [Fact]
    public async Task Unauthenticated_requests_answer_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.SendAsync(HttpMethod.Get, "/api/units", null)).StatusCode);
    }

    [Fact]
    public async Task Admin_of_tenant_A_cannot_see_or_change_units_of_tenant_B()
    {
        var token = await TokenAsync(TeamRole.Admin, TenantA);
        var foreign = Database.UnitsOfB[0];
        var before = await ScalarAsync<string>("SELECT name FROM organizations.units WHERE id = @id", ("id", foreign));

        var get = await Client.SendAsync(HttpMethod.Get, $"/api/units/{foreign}", token);
        var put = await Client.SendAsync(HttpMethod.Put, $"/api/units/{foreign}", token, Valid("Hacked"));
        var deactivate = await Client.SendAsync(HttpMethod.Post, $"/api/units/{foreign}/deactivate", token);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deactivate.StatusCode);
        Assert.Equal(before, await ScalarAsync<string>("SELECT name FROM organizations.units WHERE id = @id", ("id", foreign)));
        Assert.True(await ScalarAsync<bool>("SELECT is_active FROM organizations.units WHERE id = @id", ("id", foreign)));
    }

    [Fact]
    public async Task Unit_lists_are_isolated_between_tenants()
    {
        var tokenA = await TokenAsync(TeamRole.Admin, TenantA);
        var tokenB = await TokenAsync(TeamRole.Admin, TenantB);
        var known = Database.UnitsOfA.Concat(Database.UnitsOfB).ToHashSet();
        var tokens = new Dictionary<Guid, string> { [TenantA] = tokenA, [TenantB] = tokenB };

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenantId =>
            {
                var units = await (await Client.SendAsync(HttpMethod.Get, "/api/units", tokens[tenantId])).Content.ReadFromJsonAsync<List<UnitResponse>>(Ct);
                return units!.Select(unit => unit.Id).Where(known.Contains).ToList();
            },
            TenantA,
            Database.UnitsOfA,
            TenantB,
            Database.UnitsOfB);
    }
}
