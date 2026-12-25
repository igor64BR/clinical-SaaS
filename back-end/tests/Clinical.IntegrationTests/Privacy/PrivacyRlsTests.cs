using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Privacy;

/// <summary>Raw SQL as <c>clinical_app</c>: the privacy tables are isolated by RLS and consents are append-only.</summary>
public sealed class PrivacyRlsTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Guid TenantA => TenantDatabaseFixture.TenantA;

    private static Guid TenantB => TenantDatabaseFixture.TenantB;

    private async Task<NpgsqlConnection> OpenAsAsync(Guid? tenant, Guid? user = null)
    {
        var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await using var command = new NpgsqlCommand("SELECT set_config('app.tenant_id', @tenant, false), set_config('app.user_id', @user, false)", connection);
        command.Parameters.AddWithValue("tenant", tenant?.ToString() ?? string.Empty);
        command.Parameters.AddWithValue("user", user?.ToString() ?? string.Empty);
        await command.ExecuteScalarAsync(Ct);
        return connection;
    }

    private static async Task<long> CountConsentsAsync(NpgsqlConnection connection, Guid patient)
    {
        await using var command = new NpgsqlCommand("SELECT count(*) FROM patients.consents WHERE patient_id = @p", connection);
        command.Parameters.AddWithValue("p", patient);
        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }

    private static async Task<Guid> InsertPatientAsync(NpgsqlConnection connection, Guid tenant, Guid? userId = null)
    {
        var id = Guid.NewGuid();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO patients.patients (id, tenant_id, full_name, search_name, cpf_cipher, cpf_index, birth_date, mobile_cipher, mobile_index, origin_unit_id, created_at, created_by, user_id)
            VALUES (@id, @tenant, 'P', 'p', @bytes, @index, '1990-01-01', @bytes, @bytes, gen_random_uuid(), now(), gen_random_uuid(), @user)
            """,
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("tenant", tenant);
        command.Parameters.AddWithValue("bytes", new byte[] { 1 });
        command.Parameters.AddWithValue("index", id.ToByteArray());
        command.Parameters.AddWithValue("user", (object?)userId ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(Ct);
        return id;
    }

    private static async Task InsertConsentAsync(NpgsqlConnection connection, Guid tenant, Guid patient)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO patients.consents (id, tenant_id, patient_id, document, version, purpose, legal_basis, accepted_at, channel, recorded_by) VALUES (gen_random_uuid(), @t, @p, 'terms', '1', 'x', 'consent', now(), 'app', gen_random_uuid())",
            connection);
        command.Parameters.AddWithValue("t", tenant);
        command.Parameters.AddWithValue("p", patient);
        await command.ExecuteNonQueryAsync(Ct);
    }

    [Fact]
    public async Task Consents_are_visible_only_inside_their_tenant_and_cannot_cross_on_write()
    {
        await using var connection = await OpenAsAsync(TenantA);
        var patient = await InsertPatientAsync(connection, TenantA);
        await InsertConsentAsync(connection, TenantA, patient);

        Assert.Equal(1L, await CountConsentsAsync(connection, patient));
        await connection.DisposeAsync();
        await using var other = await OpenAsAsync(TenantB);
        Assert.Equal(0L, await CountConsentsAsync(other, patient));
        await Assert.ThrowsAsync<PostgresException>(() => InsertConsentAsync(other, TenantA, patient));
    }

    [Fact]
    public async Task Consents_are_append_only_for_the_app_role()
    {
        await using var connection = await OpenAsAsync(TenantA);
        var patient = await InsertPatientAsync(connection, TenantA);
        await InsertConsentAsync(connection, TenantA, patient);

        await using var update = new NpgsqlCommand("UPDATE patients.consents SET version = '9'", connection);
        await using var delete = new NpgsqlCommand("DELETE FROM patients.consents", connection);

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => update.ExecuteNonQueryAsync(Ct))).SqlState);
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => delete.ExecuteNonQueryAsync(Ct))).SqlState);
    }

    [Fact]
    public async Task Requests_and_exports_have_rls_enabled_and_forced_with_the_tenant_policy()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(
            """
            SELECT c.relname || ':' || c.relrowsecurity || ':' || c.relforcerowsecurity || ':' || (SELECT count(*) FROM pg_policies p WHERE p.schemaname = 'patients' AND p.tablename = c.relname AND p.policyname = 'tenant_isolation')
            FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'patients' AND c.relname IN ('consents', 'data_subject_requests', 'data_exports', 'patient_account_links') ORDER BY 1
            """,
            connection);
        var rows = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            rows.Add(reader.GetString(0));
        }

        Assert.Equal(["consents:true:true:1", "data_exports:true:true:1", "data_subject_requests:true:true:1", "patient_account_links:true:true:1"], rows);
    }

    [Fact]
    public async Task Account_reads_only_its_own_patient_rows_before_a_tenant_is_chosen()
    {
        var me = Guid.NewGuid();
        Guid mine;
        await using (var seed = await OpenAsAsync(TenantA))
        {
            mine = await InsertPatientAsync(seed, TenantA, me);
            await InsertPatientAsync(seed, TenantA, Guid.NewGuid());
        }

        await using var noTenant = await OpenAsAsync(null, me);
        await using var command = new NpgsqlCommand("SELECT id FROM patients.patients", noTenant);
        var ids = new List<Guid>();
        await using (var reader = await command.ExecuteReaderAsync(Ct))
        {
            while (await reader.ReadAsync(Ct))
            {
                ids.Add(reader.GetGuid(0));
            }
        }

        Assert.Equal([mine], ids);
        await noTenant.DisposeAsync();
        await using var stranger = await OpenAsAsync(null, Guid.NewGuid());
        await using var none = new NpgsqlCommand("SELECT count(*) FROM patients.patients", stranger);
        Assert.Equal(0L, (long)(await none.ExecuteScalarAsync(Ct))!);
    }
}
