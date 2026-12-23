using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.MedicalRecords;

/// <summary>Raw SQL as <c>clinical_app</c>: RLS isolates every table and the role can only SELECT and INSERT (append-only).</summary>
public sealed class MedicalRecordsRlsTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Guid TenantA => TenantDatabaseFixture.TenantA;

    private static Guid TenantB => TenantDatabaseFixture.TenantB;

    private static readonly string[] Tables = ["medical_records", "anamnesis_versions", "evolutions", "addenda"];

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

    private static async Task<long> ScalarLongAsync(NpgsqlConnection connection, string sql) => Convert.ToInt64(await ExecuteAsync(connection, sql), System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<(Guid Record, Guid Evolution)> InsertChainAsync(NpgsqlConnection connection, Guid tenant)
    {
        var record = Guid.NewGuid();
        var evolution = Guid.NewGuid();
        await ExecuteAsync(connection, "INSERT INTO medical_records.medical_records (id, tenant_id, patient_id, unit_id, created_by, created_at) VALUES (@r, @t, gen_random_uuid(), gen_random_uuid(), gen_random_uuid(), now())", ("r", record), ("t", tenant));
        await ExecuteAsync(connection, "INSERT INTO medical_records.anamnesis_versions (id, tenant_id, medical_record_id, version, template_specialty, template_version, answers, author_user_id, unit_id, created_at) VALUES (gen_random_uuid(), @t, @r, 1, 'dentistry', 'v', '{}'::jsonb, gen_random_uuid(), gen_random_uuid(), now())", ("t", tenant), ("r", record));
        await ExecuteAsync(connection, "INSERT INTO medical_records.evolutions (id, tenant_id, medical_record_id, text, author_user_id, unit_id, created_at) VALUES (@e, @t, @r, 'note', gen_random_uuid(), gen_random_uuid(), now())", ("e", evolution), ("t", tenant), ("r", record));
        await ExecuteAsync(connection, "INSERT INTO medical_records.addenda (id, tenant_id, evolution_id, reason, text, author_user_id, unit_id, created_at) VALUES (gen_random_uuid(), @t, @e, 'r', 't', gen_random_uuid(), gen_random_uuid(), now())", ("t", tenant), ("e", evolution));
        return (record, evolution);
    }

    private static Task<long> CountAllAsync(NpgsqlConnection connection) =>
        ScalarLongAsync(connection, "SELECT " + string.Join(" + ", Tables.Select(t => $"(SELECT count(*) FROM medical_records.{t})")));

    [Fact]
    public async Task Every_table_is_visible_only_inside_its_tenant()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertChainAsync(connection, TenantA);
        Assert.True(await CountAllAsync(connection) >= 4);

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

    [Theory]
    [InlineData("UPDATE medical_records.evolutions SET text = 'changed'")]
    [InlineData("DELETE FROM medical_records.evolutions")]
    [InlineData("UPDATE medical_records.addenda SET text = 'changed'")]
    [InlineData("DELETE FROM medical_records.addenda")]
    [InlineData("UPDATE medical_records.anamnesis_versions SET answers = '{}'::jsonb")]
    [InlineData("DELETE FROM medical_records.anamnesis_versions")]
    [InlineData("UPDATE medical_records.medical_records SET unit_id = gen_random_uuid()")]
    [InlineData("DELETE FROM medical_records.medical_records")]
    [InlineData("TRUNCATE medical_records.evolutions")]
    [InlineData("UPDATE audit.clinical_access_events SET action = 'read'")]
    [InlineData("DELETE FROM audit.clinical_access_events")]
    [InlineData("TRUNCATE audit.clinical_access_events")]
    [InlineData("UPDATE audit.access_denied_events SET resource = 'x'")]
    [InlineData("DELETE FROM audit.access_denied_events")]
    [InlineData("TRUNCATE audit.access_denied_events")]
    public async Task Runtime_role_cannot_update_delete_or_truncate_clinical_records_or_their_audit(string sql)
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertChainAsync(connection, TenantA);

        var error = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact]
    public async Task Platform_role_can_only_select()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.PlatformConnectionString);

        Assert.NotNull(await ExecuteAsync(connection, "SELECT count(*) FROM medical_records.evolutions"));
        var error = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, "DELETE FROM medical_records.evolutions"));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }
}
