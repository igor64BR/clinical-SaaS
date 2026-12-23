using System.Net;
using Clinical.Audit.Persistence;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinical.IntegrationTests.Identity;

[Collection(ApiTestGroup.Name)]
public sealed class AccessDeniedAuditTests(ApiFixture api) : ApiTestBase(api)
{
    [Fact]
    public async Task Secretary_creating_a_unit_gets_403_and_one_event_without_personal_data()
    {
        var (userId, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));
        var session = await Client.LoginOkAsync(email);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/units", session.AccessToken, new { name = "secret body that must not be logged" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(
            "SELECT tenant_id, unit_id, permission, method, route, trace_id FROM audit.access_denied_events WHERE user_id = @u",
            connection);
        command.Parameters.AddWithValue("u", userId);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        Assert.True(await reader.ReadAsync(Ct));
        Assert.Equal(TenantA, reader.GetGuid(0));
        Assert.Equal(Database.UnitsOfA[0], reader.GetGuid(1));
        Assert.Equal(Permissions.UnitsManage, reader.GetString(2));
        Assert.Equal("POST", reader.GetString(3));
        Assert.Equal("/api/units", reader.GetString(4));
        Assert.False(string.IsNullOrEmpty(reader.GetString(5)));
        Assert.False(await reader.ReadAsync(Ct));
    }

    [Fact]
    public async Task Event_table_has_no_column_for_body_query_or_personal_data()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(
            "SELECT column_name FROM information_schema.columns WHERE table_schema = 'audit' AND table_name = 'access_denied_events' ORDER BY column_name",
            connection);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var columns = new List<string>();
        while (await reader.ReadAsync(Ct))
        {
            columns.Add(reader.GetString(0));
        }

        Assert.Equal(["action", "client_ip", "id", "method", "occurred_at", "patient_id", "permission", "resource", "route", "tenant_id", "trace_id", "unit_id", "user_agent", "user_id"], columns);
    }

    [Fact]
    public async Task Denied_events_are_isolated_between_tenants()
    {
        var (userA, emailA) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));
        var (userB, emailB) = await NewUserAsync(false, (TenantB, Database.UnitsOfB[0], TeamRole.Secretary));
        foreach (var email in new[] { emailA, emailB })
        {
            var session = await Client.LoginOkAsync(email);
            await Client.SendAsync(HttpMethod.Post, "/api/units", session.AccessToken, new { });
        }

        var ids = new Dictionary<Guid, Guid>();
        foreach (var user in new[] { userA, userB })
        {
            ids[user] = await ScalarAsync<Guid>("SELECT id FROM audit.access_denied_events WHERE user_id = @u", ("u", user));
        }

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenantId =>
            {
                await using var context = CreateAuditContext(tenantId);
                var seen = await context.AccessDeniedEvents.Select(e => e.Id).ToListAsync(Ct);
                return seen.Where(ids.Values.Contains).ToList();
            },
            TenantA,
            [ids[userA]],
            TenantB,
            [ids[userB]]);
    }

    [Fact]
    public async Task Events_without_tenant_are_readable_only_by_the_platform_role()
    {
        var (userId, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary), (TenantB, Database.UnitsOfB[0], TeamRole.Secretary));
        var session = await Client.LoginOkAsync(email);
        await Client.SendAsync(HttpMethod.Post, "/api/auth/select-organization", session.AccessToken, new { organizationId = Guid.NewGuid() });

        await using var app = await TenantDatabaseFixture.OpenAsync(Database.AppConnectionString);
        await using var platform = await TenantDatabaseFixture.OpenAsync(Database.PlatformConnectionString);
        await using var asApp = new NpgsqlCommand("SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u", app);
        asApp.Parameters.AddWithValue("u", userId);
        await using var asPlatform = new NpgsqlCommand("SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u AND tenant_id IS NULL", platform);
        asPlatform.Parameters.AddWithValue("u", userId);

        Assert.Equal(0L, await asApp.ExecuteScalarAsync(Ct));
        Assert.Equal(1L, await asPlatform.ExecuteScalarAsync(Ct));
    }

    [Fact]
    public async Task App_role_cannot_forge_an_event_for_another_tenant()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.AppConnectionString);
        await using var set = new NpgsqlCommand("SELECT set_config('app.tenant_id', @t, false)", connection);
        set.Parameters.AddWithValue("t", TenantA.ToString());
        await set.ExecuteNonQueryAsync(Ct);
        await using var insert = new NpgsqlCommand(
            "INSERT INTO audit.access_denied_events (id, tenant_id, permission, method, route, occurred_at) VALUES (gen_random_uuid(), @b, 'x', 'GET', '/x', now())",
            connection);
        insert.Parameters.AddWithValue("b", TenantB);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => insert.ExecuteNonQueryAsync(Ct));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    private AuditDbContext CreateAuditContext(Guid tenantId)
    {
        var tenantContext = new TenantContext { TenantId = tenantId };
        var builder = new DbContextOptionsBuilder<AuditDbContext>();
        builder.ConfigureModuleDb(Database.AppConnectionString, AuditDbContext.SchemaName, new TenantConnectionInterceptor(tenantContext));
        return new AuditDbContext(builder.Options, tenantContext);
    }
}
