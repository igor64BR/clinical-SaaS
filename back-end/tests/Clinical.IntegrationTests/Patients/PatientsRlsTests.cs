using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Patients;

/// <summary>Raw SQL as <c>clinical_app</c>: RLS must isolate patients and guardianships, with no ORM filter involved.</summary>
public sealed class PatientsRlsTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Guid TenantA => TenantDatabaseFixture.TenantA;

    private static Guid TenantB => TenantDatabaseFixture.TenantB;

    /// <summary>The app pool has one physical connection, so tests switch tenant on the same connection.</summary>
    private async Task<NpgsqlConnection> OpenAsAsync(Guid? tenant)
    {
        var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await SetTenantAsync(connection, tenant);
        return connection;
    }

    private static async Task SetTenantAsync(NpgsqlConnection connection, Guid? tenant)
    {
        await using var command = new NpgsqlCommand("SELECT set_config('app.tenant_id', @tenant, false)", connection);
        command.Parameters.AddWithValue("tenant", tenant?.ToString() ?? string.Empty);
        await command.ExecuteScalarAsync(Ct);
    }

    private static async Task<Guid> InsertPatientAsync(NpgsqlConnection connection, Guid tenant, byte[]? cpfIndex = null)
    {
        var id = Guid.NewGuid();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO patients.patients (id, tenant_id, full_name, search_name, cpf_cipher, cpf_index, birth_date, mobile_cipher, mobile_index, origin_unit_id, created_at, created_by)
            VALUES (@id, @tenant, 'P', 'p', @bytes, @index, '1990-01-01', @bytes, @bytes, gen_random_uuid(), now(), gen_random_uuid())
            """,
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("tenant", tenant);
        command.Parameters.AddWithValue("bytes", new byte[] { 1 });
        command.Parameters.AddWithValue("index", cpfIndex ?? id.ToByteArray());
        await command.ExecuteNonQueryAsync(Ct);
        return id;
    }

    [Fact]
    public async Task Patients_and_guardianships_are_visible_only_inside_their_tenant()
    {
        await using var connection = await OpenAsAsync(TenantA);
        var patientA = await InsertPatientAsync(connection, TenantA);
        var guardianA = await InsertPatientAsync(connection, TenantA);
        await using (var link = new NpgsqlCommand(
            "INSERT INTO patients.guardianships (id, tenant_id, patient_id, guardian_patient_id, status, created_at) VALUES (gen_random_uuid(), @tenant, @p, @g, 'pending_document', now())",
            connection))
        {
            link.Parameters.AddWithValue("tenant", TenantA);
            link.Parameters.AddWithValue("p", patientA);
            link.Parameters.AddWithValue("g", guardianA);
            await link.ExecuteNonQueryAsync(Ct);
        }

        await using var countA = new NpgsqlCommand("SELECT count(*) FROM patients.guardianships WHERE patient_id = @p", connection);
        countA.Parameters.AddWithValue("p", patientA);
        Assert.Equal(1L, await countA.ExecuteScalarAsync(Ct));

        await SetTenantAsync(connection, TenantB);
        await using var countB = new NpgsqlCommand(
            "SELECT (SELECT count(*) FROM patients.patients WHERE id IN (@p, @g)) + (SELECT count(*) FROM patients.guardianships WHERE patient_id = @p)",
            connection);
        countB.Parameters.AddWithValue("p", patientA);
        countB.Parameters.AddWithValue("g", guardianA);
        Assert.Equal(0L, await countB.ExecuteScalarAsync(Ct));
    }

    [Fact]
    public async Task Insert_for_another_tenant_is_rejected()
    {
        await using var connection = await OpenAsAsync(TenantA);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => InsertPatientAsync(connection, TenantB));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    [Fact]
    public async Task Without_tenant_nothing_is_visible()
    {
        await using var none = await OpenAsAsync(null);
        await using var count = new NpgsqlCommand("SELECT count(*) FROM patients.patients", none);

        Assert.Equal(0L, await count.ExecuteScalarAsync(Ct));
    }

    [Fact]
    public async Task Cpf_index_is_unique_per_tenant_only()
    {
        await using var connection = await OpenAsAsync(TenantA);
        var index = new byte[] { 9, 9, 9 };
        await InsertPatientAsync(connection, TenantA, index);
        await SetTenantAsync(connection, TenantB);
        await InsertPatientAsync(connection, TenantB, index);
        await SetTenantAsync(connection, TenantA);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertPatientAsync(connection, TenantA, index));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }
}
