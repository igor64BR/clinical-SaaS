using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Persistence;

public sealed class RowLevelSecurityTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Select_without_filter_returns_only_rows_of_the_session_tenant()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await SetTenantAsync(connection, TenantDatabaseFixture.TenantA);

        var tenantIds = await ScalarListAsync<Guid>(connection, "SELECT DISTINCT tenant_id FROM organizations.units");

        Assert.Equal([TenantDatabaseFixture.TenantA], tenantIds);
    }

    [Fact]
    public async Task Insert_for_another_tenant_is_rejected_by_policy()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await SetTenantAsync(connection, TenantDatabaseFixture.TenantA);
        await using var command = new NpgsqlCommand(
            "INSERT INTO organizations.units (id, tenant_id, name, created_at) VALUES (gen_random_uuid(), @tenant, 'x', now())",
            connection);
        command.Parameters.AddWithValue("tenant", TenantDatabaseFixture.TenantB);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(Ct));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    [Fact]
    public async Task Update_of_another_tenant_row_changes_nothing()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await SetTenantAsync(connection, TenantDatabaseFixture.TenantA);
        await using var command = new NpgsqlCommand("UPDATE organizations.units SET name = 'hacked' WHERE tenant_id = @tenant", connection);
        command.Parameters.AddWithValue("tenant", TenantDatabaseFixture.TenantB);

        var affected = await command.ExecuteNonQueryAsync(Ct);

        Assert.Equal(0, affected);
    }

    [Fact]
    public async Task Select_without_tenant_returns_no_rows()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);

        var rows = await ScalarListAsync<Guid>(connection, "SELECT id FROM organizations.units");

        Assert.Empty(rows);
    }

    [Fact]
    public async Task Pooled_connection_does_not_keep_previous_tenant()
    {
        await using (var first = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString))
        {
            await SetTenantAsync(first, TenantDatabaseFixture.TenantA);
        }

        await using var second = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        var rows = await ScalarListAsync<Guid>(second, "SELECT id FROM organizations.units");

        Assert.Empty(rows);
    }

    [Fact]
    public async Task Owner_is_also_subject_to_rls()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.MigratorConnectionString);

        var rows = await ScalarListAsync<Guid>(connection, "SELECT id FROM organizations.units");

        Assert.Empty(rows);
    }

    [Fact]
    public async Task App_role_has_no_bypass_and_platform_role_bypasses_but_only_reads()
    {
        await using var superuser = await TenantDatabaseFixture.OpenAsync(database.SuperuserConnectionString);
        var flags = await ScalarListAsync<string>(
            superuser,
            "SELECT rolname || ':' || rolbypassrls::text || ':' || rolsuper::text FROM pg_roles WHERE rolname LIKE 'clinical_%' ORDER BY rolname");
        Assert.Equal(
            ["clinical_app:false:false", "clinical_migrator:false:false", "clinical_platform:true:false"],
            flags);

        await using var platform = await TenantDatabaseFixture.OpenAsync(database.PlatformConnectionString);
        var all = await ScalarListAsync<Guid>(platform, "SELECT id FROM organizations.units");
        Assert.Equal(database.UnitsOfA.Count + database.UnitsOfB.Count, all.Count);

        await using var write = new NpgsqlCommand("UPDATE organizations.units SET name = 'x'", platform);
        var exception = await Assert.ThrowsAsync<PostgresException>(() => write.ExecuteNonQueryAsync(Ct));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    private static async Task SetTenantAsync(NpgsqlConnection connection, Guid tenantId)
    {
        await using var command = new NpgsqlCommand("SELECT set_config('app.tenant_id', @id, false)", connection);
        command.Parameters.AddWithValue("id", tenantId.ToString());
        await command.ExecuteNonQueryAsync(Ct);
    }

    private static async Task<List<T>> ScalarListAsync<T>(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var values = new List<T>();
        while (await reader.ReadAsync(Ct))
        {
            values.Add(reader.GetFieldValue<T>(0));
        }

        return values;
    }
}
