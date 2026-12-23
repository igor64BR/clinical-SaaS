using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Catalog;

/// <summary>Raw SQL as <c>clinical_app</c>: RLS must isolate catalog tables, with no ORM filter involved.</summary>
public sealed class CatalogRlsTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Guid TenantA => TenantDatabaseFixture.TenantA;

    private static Guid TenantB => TenantDatabaseFixture.TenantB;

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

    private static async Task<Guid> InsertServiceAsync(NpgsqlConnection connection, Guid tenant, string? key = null)
    {
        var id = Guid.NewGuid();
        await using var command = new NpgsqlCommand(
            "INSERT INTO catalog.services (id, tenant_id, name, name_key, duration_minutes, price, is_active, created_at) VALUES (@id, @tenant, 'S', @key, 30, 10, true, now())",
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("tenant", tenant);
        command.Parameters.AddWithValue("key", key ?? id.ToString());
        await command.ExecuteNonQueryAsync(Ct);
        return id;
    }

    private static async Task InsertLinkAsync(NpgsqlConnection connection, Guid tenant, Guid service)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO catalog.service_clinicians (id, tenant_id, service_id, unit_id, clinician_user_id) VALUES (gen_random_uuid(), @tenant, @service, gen_random_uuid(), gen_random_uuid())",
            connection);
        command.Parameters.AddWithValue("tenant", tenant);
        command.Parameters.AddWithValue("service", service);
        await command.ExecuteNonQueryAsync(Ct);
    }

    [Fact]
    public async Task Services_and_links_are_visible_only_inside_their_tenant()
    {
        await using var connection = await OpenAsAsync(TenantA);
        var service = await InsertServiceAsync(connection, TenantA);
        await InsertLinkAsync(connection, TenantA, service);
        await using var own = new NpgsqlCommand("SELECT count(*) FROM catalog.service_clinicians WHERE service_id = @s", connection);
        own.Parameters.AddWithValue("s", service);
        Assert.Equal(1L, await own.ExecuteScalarAsync(Ct));

        await SetTenantAsync(connection, TenantB);
        await using var foreign = new NpgsqlCommand(
            "SELECT (SELECT count(*) FROM catalog.services WHERE id = @s) + (SELECT count(*) FROM catalog.service_clinicians WHERE service_id = @s)",
            connection);
        foreign.Parameters.AddWithValue("s", service);
        Assert.Equal(0L, await foreign.ExecuteScalarAsync(Ct));
    }

    [Fact]
    public async Task Insert_for_another_tenant_is_rejected()
    {
        await using var connection = await OpenAsAsync(TenantA);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => InsertServiceAsync(connection, TenantB));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    [Fact]
    public async Task Without_tenant_nothing_is_visible()
    {
        await using var none = await OpenAsAsync(null);
        await using var count = new NpgsqlCommand("SELECT count(*) FROM catalog.services", none);

        Assert.Equal(0L, await count.ExecuteScalarAsync(Ct));
    }

    [Fact]
    public async Task Name_key_is_unique_per_tenant_only()
    {
        await using var connection = await OpenAsAsync(TenantA);
        var key = Guid.NewGuid().ToString();
        await InsertServiceAsync(connection, TenantA, key);
        await SetTenantAsync(connection, TenantB);
        await InsertServiceAsync(connection, TenantB, key);
        await SetTenantAsync(connection, TenantA);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertServiceAsync(connection, TenantA, key));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }

    [Fact]
    public async Task Duration_and_price_checks_are_enforced_by_the_database()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await using var command = new NpgsqlCommand(
            "INSERT INTO catalog.services (id, tenant_id, name, name_key, duration_minutes, price, is_active, created_at) VALUES (gen_random_uuid(), @t, 'S', gen_random_uuid()::text, 1, 10, true, now())",
            connection);
        command.Parameters.AddWithValue("t", TenantA);

        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(Ct));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }
}
