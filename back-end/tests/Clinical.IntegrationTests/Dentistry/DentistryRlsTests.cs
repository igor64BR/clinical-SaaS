using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Dentistry;

/// <summary>Raw SQL as <c>clinical_app</c>: RLS isolates every table and the ledger is append-only (RF-ODO-03).</summary>
public sealed class DentistryRlsTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Guid TenantA => TenantDatabaseFixture.TenantA;

    private static Guid TenantB => TenantDatabaseFixture.TenantB;

    private static readonly string[] Tables = ["procedures", "odontogram_entries", "treatment_plans", "treatment_plan_items", "odontogram_drafts"];

    private async Task<NpgsqlConnection> OpenAsAsync(Guid? tenant)
    {
        var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', @t, false)", ("t", tenant?.ToString() ?? string.Empty));
        return connection;
    }

    private static async Task<object?> ExecuteAsync(NpgsqlConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return await command.ExecuteScalarAsync(Ct);
    }

    private static async Task<long> ScalarLongAsync(NpgsqlConnection connection, string sql) =>
        Convert.ToInt64(await ExecuteAsync(connection, sql), System.Globalization.CultureInfo.InvariantCulture);

    private static async Task InsertChainAsync(NpgsqlConnection connection, Guid tenant)
    {
        var procedure = Guid.NewGuid();
        var plan = Guid.NewGuid();
        var item = Guid.NewGuid();
        await ExecuteAsync(connection, "INSERT INTO dentistry.procedures (id, tenant_id, unit_id, code, name, default_price, active, created_at) VALUES (@p, @t, gen_random_uuid(), @c, 'x', 10, true, now())", ("p", procedure), ("t", tenant), ("c", $"C-{procedure:N}"[..20]));
        await ExecuteAsync(connection, "INSERT INTO dentistry.treatment_plans (id, tenant_id, unit_id, patient_id, version, status, author_id, created_at, revision) VALUES (@l, @t, gen_random_uuid(), gen_random_uuid(), 1, 'draft', gen_random_uuid(), now(), 0)", ("l", plan), ("t", tenant));
        await ExecuteAsync(connection, "INSERT INTO dentistry.treatment_plan_items (id, tenant_id, plan_id, procedure_id, faces, quantity, unit_price, stage, position, status) VALUES (@i, @t, @l, @p, '{}', 1, 10, 1, 1, 'pending')", ("i", item), ("t", tenant), ("l", plan), ("p", procedure));
        await ExecuteAsync(connection, "INSERT INTO dentistry.odontogram_drafts (id, tenant_id, unit_id, patient_id, author_id, items, version, updated_at, expires_at) VALUES (gen_random_uuid(), @t, gen_random_uuid(), gen_random_uuid(), gen_random_uuid(), '[]', 1, now(), now() + interval '7 days')", ("t", tenant));
        await ExecuteAsync(connection, "INSERT INTO dentistry.odontogram_entries (id, tenant_id, unit_id, patient_id, tooth, faces, kind, code, status, evolution_id, author_id, recorded_at) VALUES (gen_random_uuid(), @t, gen_random_uuid(), gen_random_uuid(), 36, '{O}', 'condition', 'caries', NULL, gen_random_uuid(), gen_random_uuid(), now())", ("t", tenant));
    }

    private static Task<long> CountAllAsync(NpgsqlConnection connection) =>
        ScalarLongAsync(connection, "SELECT " + string.Join(" + ", Tables.Select(t => $"(SELECT count(*) FROM dentistry.{t})")));

    [Fact]
    public async Task Every_table_is_visible_only_inside_its_tenant()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertChainAsync(connection, TenantA);
        Assert.True(await CountAllAsync(connection) >= 5);

        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', @t, false)", ("t", TenantB.ToString()));
        Assert.Equal(0L, await CountAllAsync(connection));
        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', '', false)");
        Assert.Equal(0L, await CountAllAsync(connection));
    }

    [Fact]
    public async Task Insert_for_another_tenant_is_rejected()
    {
        await using var connection = await OpenAsAsync(TenantA);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertChainAsync(connection, TenantB));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact]
    public async Task Every_table_has_rls_enabled_and_forced()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);

        var count = await ScalarLongAsync(connection, "SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'dentistry' AND c.relkind = 'r' AND c.relrowsecurity AND c.relforcerowsecurity");

        Assert.Equal(Tables.Length, count);
    }

    [Theory]
    [InlineData("UPDATE dentistry.odontogram_entries SET code = 'changed'")]
    [InlineData("DELETE FROM dentistry.odontogram_entries")]
    [InlineData("TRUNCATE dentistry.odontogram_entries")]
    [InlineData("DELETE FROM dentistry.procedures")]
    [InlineData("DELETE FROM dentistry.treatment_plans")]
    [InlineData("TRUNCATE dentistry.treatment_plan_items")]
    public async Task Runtime_role_cannot_update_delete_or_truncate_what_is_append_only_or_kept(string sql)
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertChainAsync(connection, TenantA);

        var error = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact]
    public async Task Drafts_can_be_deleted_by_the_runtime_role_only_inside_their_tenant()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertChainAsync(connection, TenantA);

        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', @t, false)", ("t", TenantB.ToString()));
        await ExecuteAsync(connection, "DELETE FROM dentistry.odontogram_drafts");
        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', @t, false)", ("t", TenantA.ToString()));
        Assert.True(await ScalarLongAsync(connection, "SELECT count(*) FROM dentistry.odontogram_drafts") >= 1);

        await ExecuteAsync(connection, "DELETE FROM dentistry.odontogram_drafts");
        Assert.Equal(0L, await ScalarLongAsync(connection, "SELECT count(*) FROM dentistry.odontogram_drafts"));
    }

    [Fact]
    public async Task Platform_role_can_only_select()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.PlatformConnectionString);

        Assert.NotNull(await ExecuteAsync(connection, "SELECT count(*) FROM dentistry.odontogram_entries"));
        var error = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, "DELETE FROM dentistry.odontogram_entries"));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }
}
