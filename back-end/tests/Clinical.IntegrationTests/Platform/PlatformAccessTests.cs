using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Platform;
using Npgsql;

namespace Clinical.IntegrationTests.Platform;

[Collection(ApiTestGroup.Name)]
public sealed class PlatformAccessTests(ApiFixture api) : PlatformTestBase(api)
{
    private static readonly System.Text.Json.JsonSerializerOptions Web = new(System.Text.Json.JsonSerializerDefaults.Web);

    private static readonly (HttpMethod Method, string Url)[] Endpoints =
    [
        (HttpMethod.Get, "/api/platform/organizations"),
        (HttpMethod.Get, "/api/platform/organizations/a0000000-0000-0000-0000-00000000000a"),
        (HttpMethod.Get, "/api/platform/organizations/a0000000-0000-0000-0000-00000000000a/support?reason=Chamado%20de%20suporte%201234"),
        (HttpMethod.Get, "/api/platform/audit"),
        (HttpMethod.Get, "/api/platform/overview"),
        (HttpMethod.Post, "/api/platform/organizations"),
        (HttpMethod.Post, "/api/platform/organizations/a0000000-0000-0000-0000-00000000000a/suspend"),
        (HttpMethod.Post, "/api/platform/organizations/a0000000-0000-0000-0000-00000000000a/reactivate"),
    ];

    [Fact]
    public void Platform_permissions_are_never_part_of_a_unit_role_and_never_clinical()
    {
        foreach (var role in Enum.GetValues<TeamRole>())
        {
            Assert.DoesNotContain(Clinical.Identity.Authorization.RolePermissionMap.For(role), permission => permission.StartsWith(Permissions.PlatformPrefix, StringComparison.Ordinal));
        }

        Assert.DoesNotContain(Permissions.All, permission => permission.StartsWith(Permissions.PlatformPrefix, StringComparison.Ordinal));
        Assert.All(Permissions.Platform, permission => Assert.StartsWith(Permissions.PlatformPrefix, permission, StringComparison.Ordinal));
        Assert.Empty(Permissions.Platform.Intersect(Permissions.All));
    }

    [Fact]
    public async Task Super_admin_never_holds_a_clinical_or_unit_permission()
    {
        var token = await SuperAdminTokenAsync();

        foreach (var url in new[] { "/api/units", "/api/patients", "/api/notifications" })
        {
            var status = (await Client.SendAsync(HttpMethod.Get, url, token)).StatusCode;
            Assert.True(status is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized, $"{url} answered {status}");
        }
    }

    [Fact]
    public async Task Every_platform_endpoint_denies_team_and_patient_and_audits_it()
    {
        var tokens = new[]
        {
            await TeamTokenAsync(TeamRole.Admin),
            await TeamTokenAsync(TeamRole.Clinician, TenantB),
            await TeamTokenAsync(TeamRole.Secretary),
            await PatientTokenAsync(),
        };

        foreach (var token in tokens)
        {
            foreach (var (method, url) in Endpoints)
            {
                var response = await Client.SendAsync(method, url, token, method == HttpMethod.Post ? new { reason = "Tentativa indevida de acesso" } : null);
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }

        var denials = await ScalarAsync<long>(
            "SELECT count(*) FROM audit.access_denied_events WHERE route LIKE '/api/platform%' AND occurred_at > now() - interval '5 minutes'");
        var platformDenials = await ScalarAsync<long>(
            "SELECT count(*) FROM audit.platform_access_events WHERE result = 'denied' AND status_code = 403 AND occurred_at > now() - interval '5 minutes'");
        Assert.True(denials >= tokens.Length * Endpoints.Length);
        Assert.True(platformDenials >= tokens.Length * Endpoints.Length);
    }

    [Fact]
    public async Task Anonymous_call_is_refused()
    {
        var response = await Client.SendAsync(HttpMethod.Get, "/api/platform/overview", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Super_admin_call_is_audited_with_actor_target_and_result()
    {
        var (superId, email) = await NewUserAsync(isPlatformAdmin: true);
        var token = (await Client.LoginOkAsync(email)).AccessToken;

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/platform/organizations/{TenantA}", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var row = await ScalarAsync<string>(
            "SELECT result || ':' || target_tenant_id || ':' || action FROM audit.platform_access_events WHERE actor_user_id = @u",
            ("u", superId));
        Assert.Equal($"success:{TenantA}:GET /api/platform/organizations/{{id:guid}}", row);
    }

    [Fact]
    public async Task Support_without_reason_answers_400_returns_no_data_and_is_audited()
    {
        var (superId, email) = await NewUserAsync(isPlatformAdmin: true);
        var token = (await Client.LoginOkAsync(email)).AccessToken;

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/platform/organizations/{TenantA}/support", token);
        var tooShort = await Client.SendAsync(HttpMethod.Get, $"/api/platform/organizations/{TenantA}/support?reason=curto", token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooShort.StatusCode);
        Assert.DoesNotContain("email", await response.Content.ReadAsStringAsync(Ct), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(2L, await ScalarAsync<long>("SELECT count(*) FROM audit.platform_access_events WHERE actor_user_id = @u AND status_code = 400 AND target_tenant_id = @t", ("u", superId), ("t", TenantA)));
    }

    [Fact]
    public async Task Support_shows_team_and_units_of_that_organization_only_and_records_the_reason()
    {
        var token = await SuperAdminTokenAsync();
        var (teamA, emailA) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Clinician));
        var (teamB, _) = await NewUserAsync(false, (TenantB, Database.UnitsOfB[0], TeamRole.Clinician));
        const string reason = "Chamado 4521: erro ao entrar na unidade";

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/platform/organizations/{TenantA}/support?reason={Uri.EscapeDataString(reason)}", token);
        var body = await response.Content.ReadAsStringAsync(Ct);
        var support = System.Text.Json.JsonSerializer.Deserialize<SupportOrganizationResponse>(body, Web)!;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(support.Team, member => member.UserId == teamA && member.Email == emailA);
        Assert.DoesNotContain(support.Team, member => member.UserId == teamB);
        Assert.Equal(TenantA, support.Organization.Id);
        Assert.Contains(support.Units, unit => unit.Id == Database.UnitsOfA[0]);
        Assert.DoesNotContain(support.Units, unit => Database.UnitsOfB.Contains(unit.Id));
        Assert.DoesNotContain("patient", body, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(reason, await ScalarAsync<string>("SELECT reason FROM audit.platform_access_events WHERE target_tenant_id = @t AND status_code = 200 AND reason IS NOT NULL ORDER BY occurred_at DESC LIMIT 1", ("t", TenantA)));
    }

    [Fact]
    public async Task Audit_lists_platform_events_and_denials_with_filters()
    {
        var (superId, email) = await NewUserAsync(isPlatformAdmin: true);
        var token = (await Client.LoginOkAsync(email)).AccessToken;
        await Client.SendAsync(HttpMethod.Get, $"/api/platform/organizations/{TenantB}", token);
        var admin = await TeamTokenAsync(TeamRole.Admin);
        await Client.SendAsync(HttpMethod.Get, "/api/platform/overview", admin);

        var mine = await GetAsync<PlatformPage<PlatformAuditItem>>(token, $"/api/platform/audit?actorUserId={superId}");
        var ofTenant = await GetAsync<PlatformPage<PlatformAuditItem>>(token, $"/api/platform/audit?organizationId={TenantB}&kind=platform");
        var denied = await GetAsync<PlatformPage<PlatformAuditItem>>(token, "/api/platform/audit?kind=denied&pageSize=100");
        var future = await GetAsync<PlatformPage<PlatformAuditItem>>(token, $"/api/platform/audit?from={Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(1).ToString("O"))}");

        Assert.Contains(mine.Items, item => item.Route == "/api/platform/organizations/{id:guid}" && item.OrganizationId == TenantB);
        Assert.All(ofTenant.Items, item => Assert.Equal(TenantB, item.OrganizationId));
        Assert.Contains(denied.Items, item => item.Kind == "denied" && item.Route == "/api/platform/overview");
        Assert.Empty(future.Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.SendAsync(HttpMethod.Get, "/api/platform/audit?page=0", token)).StatusCode);
    }

    [Fact]
    public async Task Overview_returns_only_counts()
    {
        var token = await SuperAdminTokenAsync();

        var response = await Client.SendAsync(HttpMethod.Get, "/api/platform/overview", token);
        var overview = (await response.Content.ReadFromJsonAsync<PlatformOverviewResponse>(Ct))!;

        Assert.True(overview.ActiveOrganizations >= 2);
        Assert.True(overview.SuspendedOrganizations >= 0);
        Assert.True(overview.ActiveUsers >= 0);
        Assert.True(overview.AppointmentsThisMonth >= 0);
        Assert.True(overview.PaymentsThisMonth >= 0);
        Assert.Equal(
            ["activeOrganizations", "activeUsers", "appointmentsThisMonth", "paymentsThisMonth", "suspendedOrganizations"],
            System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct)).RootElement.EnumerateObject().Select(p => p.Name).Order().ToArray());
    }

    [Fact]
    public async Task Platform_role_cannot_read_clinical_or_patient_schemas()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.PlatformConnectionString);

        foreach (var table in new[] { "medical_records.evolutions", "medical_records.medical_records", "dentistry.odontogram_entries", "patients.patients", "notifications.outbox_messages", "audit.clinical_access_events", "identity.refresh_tokens" })
        {
            await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
            var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteScalarAsync(Ct));
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }
    }

    [Fact]
    public async Task Platform_role_reads_the_views_across_tenants_but_cannot_write()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.PlatformConnectionString);

        await using var read = new NpgsqlCommand("SELECT count(*) FROM platform.organizations_v WHERE id IN (@a, @b)", connection);
        read.Parameters.AddWithValue("a", TenantA);
        read.Parameters.AddWithValue("b", TenantB);
        Assert.Equal(2L, await read.ExecuteScalarAsync(Ct));
        await using var write = new NpgsqlCommand("UPDATE organizations.tenants SET name = 'x'", connection);
        var error = await Assert.ThrowsAsync<PostgresException>(() => write.ExecuteNonQueryAsync(Ct));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact]
    public async Task App_role_cannot_read_platform_audit_events_or_delete_them()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.AppConnectionString);

        await using var read = new NpgsqlCommand("SELECT count(*) FROM audit.platform_access_events", connection);
        var readError = await Assert.ThrowsAsync<PostgresException>(() => read.ExecuteScalarAsync(Ct));
        await using var delete = new NpgsqlCommand("DELETE FROM audit.platform_access_events", connection);
        var deleteError = await Assert.ThrowsAsync<PostgresException>(() => delete.ExecuteNonQueryAsync(Ct));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, readError.SqlState);
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, deleteError.SqlState);
    }
}
