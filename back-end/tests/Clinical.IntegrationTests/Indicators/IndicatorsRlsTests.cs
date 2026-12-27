using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Indicators;

/// <summary>Raw SQL as <c>clinical_app</c>: RLS isolates the preferences table.</summary>
public sealed class IndicatorsRlsTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Guid TenantA => TenantDatabaseFixture.TenantA;

    private static Guid TenantB => TenantDatabaseFixture.TenantB;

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

    private static async Task InsertAsync(NpgsqlConnection connection, Guid tenant, Guid user, string period = "month") =>
        await ExecuteAsync(connection, "INSERT INTO indicators.user_preferences (tenant_id, user_id, period, updated_at) VALUES (@t, @u, @p, now())", ("t", tenant), ("u", user), ("p", period));

    private static async Task<long> CountAsync(NpgsqlConnection connection) =>
        Convert.ToInt64(await ExecuteAsync(connection, "SELECT count(*) FROM indicators.user_preferences"), System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public async Task Rows_are_visible_only_inside_their_tenant()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertAsync(connection, TenantA, Guid.NewGuid());
        Assert.True(await CountAsync(connection) >= 1);

        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', @t, false)", ("t", TenantB.ToString()));
        Assert.Equal(0L, await CountAsync(connection));
        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', '', false)");
        Assert.Equal(0L, await CountAsync(connection));
    }

    [Fact]
    public async Task Insert_for_another_tenant_is_rejected()
    {
        await using var connection = await OpenAsAsync(TenantA);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertAsync(connection, TenantB, Guid.NewGuid()));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact]
    public async Task Update_of_another_tenant_row_changes_nothing_and_delete_is_denied()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertAsync(connection, TenantA, Guid.NewGuid());
        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', @t, false)", ("t", TenantB.ToString()));

        await ExecuteAsync(connection, "UPDATE indicators.user_preferences SET period = 'year'");
        var delete = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, "DELETE FROM indicators.user_preferences"));

        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', @t, false)", ("t", TenantA.ToString()));
        Assert.Equal(0L, Convert.ToInt64(await ExecuteAsync(connection, "SELECT count(*) FROM indicators.user_preferences WHERE period = 'year'"), System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, delete.SqlState);
    }

    [Fact]
    public async Task Constraint_rejects_an_unknown_period_and_a_second_row_per_user()
    {
        await using var connection = await OpenAsAsync(TenantA);
        var user = Guid.NewGuid();
        await InsertAsync(connection, TenantA, user);

        var unknown = await Assert.ThrowsAsync<PostgresException>(() => InsertAsync(connection, TenantA, Guid.NewGuid(), "decade"));
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() => InsertAsync(connection, TenantA, user));

        Assert.Equal(PostgresErrorCodes.CheckViolation, unknown.SqlState);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, duplicate.SqlState);
    }

    [Fact]
    public async Task Platform_role_has_no_access()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.PlatformConnectionString);

        var error = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, "SELECT count(*) FROM indicators.user_preferences"));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }
}
