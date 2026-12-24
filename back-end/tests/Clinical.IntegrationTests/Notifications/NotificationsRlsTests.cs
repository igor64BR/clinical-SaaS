using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Notifications;

/// <summary>Raw SQL as <c>clinical_app</c>: RLS isolates both tables and <c>due_tenants()</c> leaks ids only.</summary>
public sealed class NotificationsRlsTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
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

    private static async Task InsertOutboxAsync(NpgsqlConnection connection, Guid tenant, string status = "pending", int dueInMinutes = -1, Guid? id = null) =>
        await ExecuteAsync(
            connection,
            "INSERT INTO notifications.outbox_messages (id, tenant_id, type, payload, deliver_after, next_attempt_at, status, attempts, created_at) VALUES (@id, @t, 'appointment.created', '{}', now() + make_interval(mins => @m), now() + make_interval(mins => @m), @s, 0, now())",
            ("id", id ?? Guid.NewGuid()),
            ("t", tenant),
            ("s", status),
            ("m", dueInMinutes));

    private static async Task InsertNotificationAsync(NpgsqlConnection connection, Guid tenant, Guid? id = null) =>
        await ExecuteAsync(
            connection,
            "INSERT INTO notifications.user_notifications (id, tenant_id, user_id, type, title, body, created_at) VALUES (@id, @t, gen_random_uuid(), 'appointment.created', 'Title', 'Body', now())",
            ("id", id ?? Guid.NewGuid()),
            ("t", tenant));

    private static async Task<long> CountAsync(NpgsqlConnection connection, string table, Guid? id = null) =>
        Convert.ToInt64(
            id is { } row
                ? await ExecuteAsync(connection, $"SELECT count(*) FROM notifications.{table} WHERE id = @id", ("id", row))
                : await ExecuteAsync(connection, $"SELECT count(*) FROM notifications.{table}"),
            System.Globalization.CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("outbox_messages")]
    [InlineData("user_notifications")]
    public async Task Table_is_visible_only_inside_its_tenant(string table)
    {
        var id = Guid.NewGuid();
        await using var connection = await OpenAsAsync(TenantA);
        await (table == "outbox_messages" ? InsertOutboxAsync(connection, TenantA, id: id) : InsertNotificationAsync(connection, TenantA, id));
        Assert.Equal(1L, await CountAsync(connection, table, id));

        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', @t, false)", ("t", TenantB.ToString()));
        Assert.Equal(0L, await CountAsync(connection, table, id));
        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', '', false)");
        Assert.Equal(0L, await CountAsync(connection, table));
    }

    [Theory]
    [InlineData("outbox_messages")]
    [InlineData("user_notifications")]
    public async Task Insert_for_another_tenant_is_rejected(string table)
    {
        await using var connection = await OpenAsAsync(TenantA);

        var error = await Assert.ThrowsAsync<PostgresException>(() => table == "outbox_messages" ? InsertOutboxAsync(connection, TenantB) : InsertNotificationAsync(connection, TenantB));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Theory]
    [InlineData("outbox_messages")]
    [InlineData("user_notifications")]
    public async Task Runtime_role_cannot_delete_rows(string table)
    {
        await using var connection = await OpenAsAsync(TenantA);

        var error = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(connection, $"DELETE FROM notifications.{table}"));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact]
    public async Task Both_tables_force_row_level_security()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.SuperuserConnectionString);

        var forced = await ExecuteAsync(connection, "SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'notifications' AND c.relname IN ('outbox_messages', 'user_notifications') AND c.relrowsecurity AND c.relforcerowsecurity");

        Assert.Equal(2L, forced);
    }

    [Fact]
    public async Task Due_tenants_returns_only_tenant_ids_with_something_due()
    {
        await using (var a = await OpenAsAsync(TenantA))
        {
            await InsertOutboxAsync(a, TenantA, dueInMinutes: -5);
        }

        await using (var b = await OpenAsAsync(TenantB))
        {
            await InsertOutboxAsync(b, TenantB, status: "sent", dueInMinutes: -5);
        }

        await using var nobody = await OpenAsAsync(null);
        await using var command = new NpgsqlCommand("SELECT * FROM notifications.due_tenants(now())", nobody);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var ids = new List<Guid>();
        while (await reader.ReadAsync(Ct))
        {
            ids.Add(reader.GetGuid(0));
        }

        Assert.Equal(1, reader.FieldCount);
        Assert.Contains(TenantA, ids);
        Assert.DoesNotContain(TenantB, ids);
    }

    [Fact]
    public async Task Due_tenants_ignores_messages_that_are_not_due_yet()
    {
        await using var connection = await OpenAsAsync(TenantB);
        await InsertOutboxAsync(connection, TenantB, dueInMinutes: 600);

        await ExecuteAsync(connection, "SELECT set_config('app.tenant_id', '', false)");
        var due = await ExecuteAsync(connection, "SELECT count(*) FROM notifications.due_tenants(now()) WHERE tenant_id = @t", ("t", TenantB));

        Assert.Equal(0L, due);
    }

    [Fact]
    public async Task Without_the_function_the_runtime_role_still_sees_no_rows_outside_a_tenant()
    {
        await using var connection = await OpenAsAsync(null);

        Assert.Equal(0L, await CountAsync(connection, "outbox_messages"));
    }
}
