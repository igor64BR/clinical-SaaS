using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Organizations.Platform;
using Clinical.Platform;

namespace Clinical.IntegrationTests.Platform;

[Collection(ApiTestGroup.Name)]
public sealed class OrganizationEndpointsTests(ApiFixture api) : PlatformTestBase(api)
{
    [Fact]
    public async Task Super_admin_creates_an_active_organization_and_the_admin_invite_goes_through_the_outbox()
    {
        var token = await SuperAdminTokenAsync();
        var request = NewOrganization();

        var created = await CreateOrganizationAsync(token, request);
        await DispatchOutboxAsync();

        Assert.Equal("active", created.Status);
        Assert.Equal(request.Cnpj, created.Cnpj);
        Assert.True(created.InviteExpiresAt > DateTimeOffset.UtcNow.AddHours(71));
        Assert.True(created.InviteExpiresAt <= DateTimeOffset.UtcNow.AddHours(73));
        var mail = Assert.Single(Api.Emails.To(request.AdminEmail!));
        Assert.Contains("accept-invite?token=", mail.Text, StringComparison.Ordinal);
        var tokenInMail = mail.Text.Split("token=")[1].Split('\n')[0].Trim();
        var stored = await ScalarAsync<string>("SELECT token_hash FROM organizations.admin_invitations WHERE tenant_id = @t", ("t", created.Id));
        Assert.DoesNotContain(tokenInMail, stored, StringComparison.Ordinal);
        Assert.Equal(64, stored.Length);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM notifications.outbox_messages WHERE tenant_id = @t AND type = 'organization.admin-invite'", ("t", created.Id)));
    }

    [Fact]
    public async Task Cnpj_with_punctuation_is_stored_as_digits()
    {
        var token = await SuperAdminTokenAsync();
        var digits = NewCnpj();
        var formatted = $"{digits[..2]}.{digits[2..5]}.{digits[5..8]}/{digits[8..12]}-{digits[12..]}";

        var created = await CreateOrganizationAsync(token, NewOrganization(cnpj: formatted));

        Assert.Equal(digits, created.Cnpj);
    }

    [Fact]
    public async Task Duplicate_cnpj_answers_409_and_creates_nothing()
    {
        var token = await SuperAdminTokenAsync();
        var first = NewOrganization();
        await CreateOrganizationAsync(token, first);
        var second = NewOrganization(cnpj: first.Cnpj);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/platform/organizations", token, second);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM organizations.tenants WHERE slug = @s", ("s", second.Slug!)));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM organizations.admin_invitations WHERE email = @e", ("e", second.AdminEmail!)));
    }

    [Fact]
    public async Task Duplicate_slug_answers_409()
    {
        var token = await SuperAdminTokenAsync();
        var first = NewOrganization();
        await CreateOrganizationAsync(token, first);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/platform/organizations", token, NewOrganization(slug: first.Slug));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("cnpj", "11222333000182")]
    [InlineData("cnpj", "11111111111111")]
    [InlineData("slug", "Not A Slug")]
    [InlineData("slug", "ab")]
    [InlineData("adminEmail", "not-an-email")]
    [InlineData("legalName", "")]
    public async Task Invalid_field_answers_400(string field, string value)
    {
        var token = await SuperAdminTokenAsync();
        var body = new Dictionary<string, string?>
        {
            ["legalName"] = "Clinica LTDA",
            ["cnpj"] = NewCnpj(),
            ["slug"] = $"org-{Guid.NewGuid():N}"[..20],
            ["adminEmail"] = $"a-{Guid.NewGuid():N}@example.test",
            [field] = value,
        };

        var response = await Client.SendAsync(HttpMethod.Post, "/api/platform/organizations", token, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, await response.Content.ReadAsStringAsync(Ct), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Super_admin_lists_searches_pages_and_reads_detail()
    {
        var token = await SuperAdminTokenAsync();
        var marker = $"zeta{Guid.NewGuid():N}"[..14];
        var (tenant, _, _) = await NewOrganizationWithAdminAsync(token);
        await CreateOrganizationAsync(token, NewOrganization(slug: marker));

        var all = await GetAsync<PlatformPage<PlatformOrganizationItem>>(token, "/api/platform/organizations?pageSize=100");
        var found = await GetAsync<PlatformPage<PlatformOrganizationItem>>(token, $"/api/platform/organizations?search={marker}");
        var paged = await GetAsync<PlatformPage<PlatformOrganizationItem>>(token, "/api/platform/organizations?page=1&pageSize=1");
        var detail = await GetAsync<PlatformOrganizationItem>(token, $"/api/platform/organizations/{tenant}");

        Assert.Contains(all.Items, item => item.Id == TenantA);
        Assert.Contains(all.Items, item => item.Id == TenantB);
        Assert.Equal(marker, Assert.Single(found.Items).Slug);
        Assert.Single(paged.Items);
        Assert.True(paged.Total >= 3);
        Assert.Equal(1, detail.UnitCount);
        Assert.Equal(1, detail.UserCount);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, $"/api/platform/organizations/{Guid.NewGuid()}", token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.SendAsync(HttpMethod.Get, "/api/platform/organizations?pageSize=1000", token)).StatusCode);
    }

    [Fact]
    public async Task Search_treats_wildcards_as_text()
    {
        var token = await SuperAdminTokenAsync();

        var page = await GetAsync<PlatformPage<PlatformOrganizationItem>>(token, "/api/platform/organizations?search=%25");

        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task Suspending_needs_a_reason_and_a_status_change()
    {
        var token = await SuperAdminTokenAsync();
        var (tenant, _, _) = await NewOrganizationWithAdminAsync(token);

        var noReason = await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{tenant}/suspend", token, new { reason = "short" });
        var reactivateActive = await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{tenant}/reactivate", token, new { reason = "Pagamento regularizado" });
        var unknown = await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{Guid.NewGuid()}/suspend", token, new { reason = "Inadimplencia reiterada" });
        var ok = await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{tenant}/suspend", token, new { reason = "Inadimplencia reiterada" });
        var twice = await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{tenant}/suspend", token, new { reason = "Inadimplencia reiterada" });

        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, reactivateActive.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
        var reason = await ScalarAsync<string>("SELECT reason FROM audit.platform_access_events WHERE target_tenant_id = @t AND result = 'success' AND action LIKE '%suspend' ORDER BY occurred_at DESC LIMIT 1", ("t", tenant));
        Assert.Equal("Inadimplencia reiterada", reason);
    }

    [Fact]
    public async Task Suspended_organization_cannot_log_in_or_refresh_and_loses_the_active_session_but_keeps_its_data()
    {
        var token = await SuperAdminTokenAsync();
        var (tenant, unit, adminEmail) = await NewOrganizationWithAdminAsync(token);
        var (_, session) = await Client.LoginAsync(adminEmail, native: true);
        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Get, "/api/units", session!.AccessToken)).StatusCode);

        await SuspendAsync(token, tenant);

        var login = await Client.LoginAsync(adminEmail);
        var refresh = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, new { refreshToken = session.RefreshToken }, native: true);
        var withToken = await Client.SendAsync(HttpMethod.Get, "/api/units", session.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, login.Response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, withToken.StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM organizations.units WHERE id = @u", ("u", unit)));

        var reactivate = await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{tenant}/reactivate", token, new { reason = "Pagamento regularizado" });
        Assert.Equal(HttpStatusCode.NoContent, reactivate.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.LoginAsync(adminEmail)).Response.StatusCode);
    }

    [Fact]
    public async Task User_of_two_organizations_keeps_the_active_one_when_the_other_is_suspended()
    {
        var token = await SuperAdminTokenAsync();
        var (tenant, _, _) = await NewOrganizationWithAdminAsync(token);
        var (_, email) = await NewUserAsync(false, (tenant, await IdentityTestData.InsertUnitAsync(Database, tenant, "Outra"), TeamRole.Secretary), (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));

        await SuspendAsync(token, tenant);
        var session = await Client.LoginOkAsync(email);

        Assert.Equal(TenantA, session.OrganizationId);
        Assert.DoesNotContain(session.Organizations, organization => organization.Id == tenant);
    }

    [Fact]
    public async Task Super_admin_still_logs_in_when_every_organization_is_suspended()
    {
        var token = await SuperAdminTokenAsync();
        var (tenant, unit, _) = await NewOrganizationWithAdminAsync(token);
        var (_, email) = await NewUserAsync(true, (tenant, unit, TeamRole.Admin));
        await SuspendAsync(token, tenant);

        var response = await Client.LoginAsync(email);

        Assert.Equal(HttpStatusCode.OK, response.Response.StatusCode);
    }

    private async Task SuspendAsync(string token, Guid tenant) =>
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await Client.SendAsync(HttpMethod.Post, $"/api/platform/organizations/{tenant}/suspend", token, new { reason = "Inadimplencia reiterada" })).StatusCode);
}
