using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.Identity.ProfessionalRegistries;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Identity;

/// <summary>RF-IAM-14: the admin registers, validates and inactivates the CRO/UF of clinicians of the unit.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class ProfessionalRegistryTests(ApiFixture api) : ApiTestBase(api)
{
    private Guid UnitOf(Guid tenant) => tenant == TenantA ? Database.UnitsOfA[0] : Database.UnitsOfB[0];

    private async Task<string> TokenAsync(TeamRole role, Guid? tenant = null)
    {
        var tenantId = tenant ?? TenantA;
        var (_, email) = await NewUserAsync(false, (tenantId, UnitOf(tenantId), role));
        return (await Client.LoginOkAsync(email)).AccessToken;
    }

    /// <summary>A clinician with no registry row yet (test helper gives an active one by default).</summary>
    private async Task<Guid> BareClinicianAsync(Guid? tenant = null)
    {
        var tenantId = tenant ?? TenantA;
        var (id, _) = await NewUserAsync(false, (tenantId, UnitOf(tenantId), TeamRole.Clinician));
        await ScalarAsync<long>("WITH d AS (DELETE FROM identity.professional_registries WHERE user_id = @u RETURNING 1) SELECT count(*) FROM d", ("u", id));
        return id;
    }

    private Task<HttpResponseMessage> SaveAsync(string token, Guid userId, string number = "12345", string uf = "ES") =>
        Client.SendAsync(HttpMethod.Put, $"/api/professional-registries/{userId}", token, new { number, uf });

    private Task<HttpResponseMessage> ActAsync(string token, Guid userId, string action) =>
        Client.SendAsync(HttpMethod.Post, $"/api/professional-registries/{userId}/{action}", token);

    private static async Task<ProfessionalRegistryMemberResponse> ReadAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProfessionalRegistryMemberResponse>(Ct))!;
    }

    [Fact]
    public async Task Admin_registers_then_validates_then_inactivates()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var clinician = await BareClinicianAsync();

        var saved = await ReadAsync(await SaveAsync(admin, clinician, "9876", "sp"));
        Assert.Equal((RegistryStatusText.Pending, "9876", "SP", "CRO"), (saved.Status, saved.Number, saved.Uf, saved.Council));

        var validated = await ReadAsync(await ActAsync(admin, clinician, "validate"));
        Assert.Equal(RegistryStatusText.Active, validated.Status);
        Assert.NotNull(validated.ValidatedAt);

        var inactive = await ReadAsync(await ActAsync(admin, clinician, "inactivate"));
        Assert.Equal(RegistryStatusText.Inactive, inactive.Status);
        Assert.NotNull(inactive.InactivatedAt);

        var reactivated = await ReadAsync(await ActAsync(admin, clinician, "validate"));
        Assert.Equal(RegistryStatusText.Active, reactivated.Status);
        Assert.Null(reactivated.InactivatedAt);
    }

    [Fact]
    public async Task Changing_number_or_uf_sends_an_active_registry_back_to_pending()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var clinician = await BareClinicianAsync();
        await SaveAsync(admin, clinician);
        await ActAsync(admin, clinician, "validate");

        Assert.Equal(RegistryStatusText.Active, (await ReadAsync(await SaveAsync(admin, clinician))).Status);
        Assert.Equal(RegistryStatusText.Pending, (await ReadAsync(await SaveAsync(admin, clinician, "555"))).Status);
        await ActAsync(admin, clinician, "validate");
        Assert.Equal(RegistryStatusText.Pending, (await ReadAsync(await SaveAsync(admin, clinician, "555", "RJ"))).Status);
    }

    [Fact]
    public async Task List_shows_clinicians_with_status_and_a_clinician_without_row_is_pending()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var bare = await BareClinicianAsync();

        var response = await Client.SendAsync(HttpMethod.Get, "/api/professional-registries", admin);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = (await response.Content.ReadFromJsonAsync<List<ProfessionalRegistryMemberResponse>>(Ct))!;
        var row = Assert.Single(list, item => item.UserId == bare);
        Assert.Equal((RegistryStatusText.Pending, null), (row.Status, row.Number));
        Assert.All(list, item => Assert.Equal("clinician", item.Role));
    }

    [Theory]
    [InlineData("", "ES")]
    [InlineData("12a", "ES")]
    [InlineData("123", "XX")]
    [InlineData("123", "E")]
    public async Task Invalid_number_or_uf_is_a_validation_problem(string number, string uf)
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var clinician = await BareClinicianAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await SaveAsync(admin, clinician, number, uf)).StatusCode);
    }

    [Fact]
    public async Task Validate_without_a_registered_number_is_a_conflict()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var clinician = await BareClinicianAsync();

        Assert.Equal(HttpStatusCode.Conflict, (await ActAsync(admin, clinician, "validate")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await ActAsync(admin, clinician, "inactivate")).StatusCode);
    }

    [Fact]
    public async Task Only_a_clinician_of_the_unit_can_hold_a_registry()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var (secretary, _) = await NewUserAsync(false, (TenantA, UnitOf(TenantA), TeamRole.Secretary));

        Assert.Equal(HttpStatusCode.NotFound, (await SaveAsync(admin, secretary)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SaveAsync(admin, Guid.NewGuid())).StatusCode);
    }

    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Clinician)]
    public async Task Non_admin_roles_are_denied_and_audited(TeamRole role)
    {
        var (userId, email) = await NewUserAsync(false, (TenantA, UnitOf(TenantA), role));
        var token = (await Client.LoginOkAsync(email)).AccessToken;
        var target = await BareClinicianAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, "/api/professional-registries", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SaveAsync(token, target)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ActAsync(token, userId, "validate")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ActAsync(token, target, "inactivate")).StatusCode);

        var denied = await ScalarAsync<long>(
            "SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u AND permission = 'professional-registries.manage'",
            ("u", userId));
        Assert.Equal(4, denied);
    }

    [Fact]
    public async Task Tenant_a_admin_never_sees_or_changes_a_registry_of_tenant_b()
    {
        var adminA = await TokenAsync(TeamRole.Admin, TenantA);
        var adminB = await TokenAsync(TeamRole.Admin, TenantB);
        var clinicianA = await BareClinicianAsync(TenantA);
        var clinicianB = await BareClinicianAsync(TenantB);
        await SaveAsync(adminA, clinicianA, "111");
        await SaveAsync(adminB, clinicianB, "222");

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant =>
            {
                var token = tenant == TenantA ? adminA : adminB;
                var response = await Client.SendAsync(HttpMethod.Get, "/api/professional-registries", token);
                var list = await response.Content.ReadFromJsonAsync<List<ProfessionalRegistryMemberResponse>>(Ct);
                return list!.Where(item => item.Number is "111" or "222").Select(item => item.UserId).ToList();
            },
            TenantA,
            [clinicianA],
            TenantB,
            [clinicianB]);

        Assert.Equal(HttpStatusCode.NotFound, (await ActAsync(adminA, clinicianB, "validate")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SaveAsync(adminA, clinicianB, "333")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, $"/api/professional-registries/{clinicianB}", adminA)).StatusCode);
        Assert.Equal("pending", await ScalarAsync<string>("SELECT status FROM identity.professional_registries WHERE user_id = @u", ("u", clinicianB)));
    }

    [Fact]
    public void Only_the_unit_admin_holds_the_permission()
    {
        Assert.Contains(Permissions.ProfessionalRegistriesManage, Clinical.Identity.Authorization.RolePermissionMap.For(TeamRole.Admin));
        Assert.DoesNotContain(Permissions.ProfessionalRegistriesManage, Clinical.Identity.Authorization.RolePermissionMap.For(TeamRole.Secretary));
        Assert.DoesNotContain(Permissions.ProfessionalRegistriesManage, Clinical.Identity.Authorization.RolePermissionMap.For(TeamRole.Clinician));
        Assert.DoesNotContain(Permissions.ProfessionalRegistriesManage, Permissions.Platform);
    }

    [Fact]
    public async Task Unauthenticated_is_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.SendAsync(HttpMethod.Get, "/api/professional-registries", null)).StatusCode);
    }

    private static class RegistryStatusText
    {
        public const string Pending = "pending";
        public const string Active = "active";
        public const string Inactive = "inactive";
    }
}
