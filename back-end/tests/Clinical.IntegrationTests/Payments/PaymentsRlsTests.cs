using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Payments;

/// <summary>Raw SQL as <c>clinical_app</c>: RLS isolates every table and financial records are insert-only.</summary>
public sealed class PaymentsRlsTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Guid TenantA => TenantDatabaseFixture.TenantA;

    private static Guid TenantB => TenantDatabaseFixture.TenantB;

    private static readonly string[] Tables = ["charges", "payments", "refunds"];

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

    private static async Task<long> CountAllAsync(NpgsqlConnection connection) =>
        Convert.ToInt64(await ExecuteAsync(connection, "SELECT " + string.Join(" + ", Tables.Select(t => $"(SELECT count(*) FROM payments.{t})"))), System.Globalization.CultureInfo.InvariantCulture);

    private static async Task InsertChainAsync(NpgsqlConnection connection, Guid tenant)
    {
        var charge = Guid.NewGuid();
        var payment = Guid.NewGuid();
        await ExecuteAsync(connection, "INSERT INTO payments.charges (id, tenant_id, unit_id, appointment_id, patient_id, service_id, service_name, amount_cents, currency, created_at, created_by) VALUES (@c, @t, gen_random_uuid(), gen_random_uuid(), gen_random_uuid(), gen_random_uuid(), 'Svc', 15000, 'BRL', now(), gen_random_uuid())", ("c", charge), ("t", tenant));
        await ExecuteAsync(connection, "INSERT INTO payments.payments (id, tenant_id, charge_id, method, amount_cents, recorded_at, recorded_by) VALUES (@p, @t, @c, 'cash', 5000, now(), gen_random_uuid())", ("p", payment), ("t", tenant), ("c", charge));
        await ExecuteAsync(connection, "INSERT INTO payments.refunds (id, tenant_id, payment_id, amount_cents, reason, refunded_at, refunded_by) VALUES (gen_random_uuid(), @t, @p, 1000, 'r', now(), gen_random_uuid())", ("t", tenant), ("p", payment));
    }

    [Fact]
    public async Task Every_table_is_visible_only_inside_its_tenant()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertChainAsync(connection, TenantA);
        Assert.True(await CountAllAsync(connection) >= 3);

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
    [InlineData("UPDATE payments.charges SET amount_cents = 1")]
    [InlineData("DELETE FROM payments.charges")]
    [InlineData("TRUNCATE payments.charges")]
    [InlineData("UPDATE payments.payments SET amount_cents = 1")]
    [InlineData("DELETE FROM payments.payments")]
    [InlineData("TRUNCATE payments.payments")]
    [InlineData("UPDATE payments.refunds SET amount_cents = 1")]
    [InlineData("DELETE FROM payments.refunds")]
    [InlineData("TRUNCATE payments.refunds")]
    public async Task Runtime_role_cannot_update_delete_or_truncate_financial_records(string sql)
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertChainAsync(connection, TenantA);

        var error = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact]
    public async Task Constraints_reject_non_positive_amounts_and_unknown_methods()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertChainAsync(connection, TenantA);
        var charge = await ExecuteAsync(connection, "SELECT id FROM payments.charges LIMIT 1");

        var zero = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, "INSERT INTO payments.payments (id, tenant_id, charge_id, method, amount_cents, recorded_at, recorded_by) VALUES (gen_random_uuid(), @t, @c, 'cash', 0, now(), gen_random_uuid())", ("t", TenantA), ("c", charge!)));
        var unknown = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, "INSERT INTO payments.payments (id, tenant_id, charge_id, method, amount_cents, recorded_at, recorded_by) VALUES (gen_random_uuid(), @t, @c, 'barter', 10, now(), gen_random_uuid())", ("t", TenantA), ("c", charge!)));

        Assert.Equal(PostgresErrorCodes.CheckViolation, zero.SqlState);
        Assert.Equal(PostgresErrorCodes.CheckViolation, unknown.SqlState);
    }

    [Fact]
    public async Task Platform_role_can_only_select()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.PlatformConnectionString);

        Assert.NotNull(await ExecuteAsync(connection, "SELECT count(*) FROM payments.payments"));
        var error = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, "DELETE FROM payments.payments"));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }
}
