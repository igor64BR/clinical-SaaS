using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Scheduling;

/// <summary>Raw SQL as <c>clinical_app</c>: RLS must isolate every scheduling table with no ORM filter involved; the exclusion constraint must hold.</summary>
public sealed class SchedulingRlsTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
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

    private static async Task<Guid> InsertAppointmentAsync(NpgsqlConnection connection, Guid tenant, Guid clinician, DateTimeOffset start, int minutes = 30, string status = "Confirmed")
    {
        var id = Guid.NewGuid();
        await using var command = new NpgsqlCommand(
            "INSERT INTO scheduling.appointments (id, tenant_id, unit_id, clinician_user_id, patient_id, service_id, service_name, starts_at, ends_at, status, created_at, created_by) " +
            "VALUES (@id, @tenant, gen_random_uuid(), @clinician, gen_random_uuid(), gen_random_uuid(), 'S', @start, @end, @status, now(), @clinician)",
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("tenant", tenant);
        command.Parameters.AddWithValue("clinician", clinician);
        command.Parameters.AddWithValue("start", start.ToUniversalTime());
        command.Parameters.AddWithValue("end", start.AddMinutes(minutes).ToUniversalTime());
        command.Parameters.AddWithValue("status", status);
        await command.ExecuteNonQueryAsync(Ct);
        return id;
    }

    private static async Task InsertHourAndBlockAsync(NpgsqlConnection connection, Guid tenant)
    {
        await using var hour = new NpgsqlCommand(
            "INSERT INTO scheduling.working_hours (id, tenant_id, unit_id, clinician_user_id, weekday, start_time, end_time) VALUES (gen_random_uuid(), @t, gen_random_uuid(), gen_random_uuid(), 1, '08:00', '12:00')",
            connection);
        hour.Parameters.AddWithValue("t", tenant);
        await hour.ExecuteNonQueryAsync(Ct);
        await using var block = new NpgsqlCommand(
            "INSERT INTO scheduling.schedule_blocks (id, tenant_id, unit_id, date, created_at, created_by) VALUES (gen_random_uuid(), @t, gen_random_uuid(), current_date, now(), gen_random_uuid())",
            connection);
        block.Parameters.AddWithValue("t", tenant);
        await block.ExecuteNonQueryAsync(Ct);
    }

    /// <summary>Rows of <paramref name="owner"/> visible on the connection; other tests may leave rows of other tenants.</summary>
    private static async Task<long> CountOfAsync(NpgsqlConnection connection, Guid owner)
    {
        await using var command = new NpgsqlCommand(
            "SELECT (SELECT count(*) FROM scheduling.appointments WHERE tenant_id = @o) + (SELECT count(*) FROM scheduling.working_hours WHERE tenant_id = @o) + (SELECT count(*) FROM scheduling.schedule_blocks WHERE tenant_id = @o)",
            connection);
        command.Parameters.AddWithValue("o", owner);
        return (long)(await command.ExecuteScalarAsync(Ct))!;
    }

    [Fact]
    public async Task Every_table_is_visible_only_inside_its_tenant()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertAppointmentAsync(connection, TenantA, Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(1));
        await InsertHourAndBlockAsync(connection, TenantA);
        Assert.True(await CountOfAsync(connection, TenantA) >= 3);

        await SetTenantAsync(connection, TenantB);
        Assert.Equal(0L, await CountOfAsync(connection, TenantA));
    }

    [Fact]
    public async Task Insert_for_another_tenant_is_rejected_on_every_table()
    {
        await using var connection = await OpenAsAsync(TenantA);

        var appointment = await Assert.ThrowsAsync<PostgresException>(() => InsertAppointmentAsync(connection, TenantB, Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(1)));
        var others = await Assert.ThrowsAsync<PostgresException>(() => InsertHourAndBlockAsync(connection, TenantB));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, appointment.SqlState);
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, others.SqlState);
    }

    [Fact]
    public async Task Without_tenant_nothing_is_visible()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await InsertAppointmentAsync(connection, TenantA, Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(1));
        await SetTenantAsync(connection, null);

        Assert.Equal(0L, await CountOfAsync(connection, TenantA));
    }

    [Fact]
    public async Task Overlapping_blocking_appointments_of_one_clinician_violate_the_exclusion_constraint()
    {
        await using var connection = await OpenAsAsync(TenantA);
        var clinician = Guid.NewGuid();
        var start = DateTimeOffset.UtcNow.AddDays(3);
        await InsertAppointmentAsync(connection, TenantA, clinician, start, 60);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertAppointmentAsync(connection, TenantA, clinician, start.AddMinutes(30)));

        Assert.Equal(PostgresErrorCodes.ExclusionViolation, error.SqlState);
        await InsertAppointmentAsync(connection, TenantA, clinician, start.AddMinutes(60));
        await InsertAppointmentAsync(connection, TenantA, clinician, start.AddMinutes(-30));
    }

    [Theory]
    [InlineData("CancelledByClinic")]
    [InlineData("CancelledByPatient")]
    [InlineData("NoShow")]
    [InlineData("Expired")]
    public async Task Non_blocking_states_do_not_hold_the_time(string status)
    {
        await using var connection = await OpenAsAsync(TenantA);
        var clinician = Guid.NewGuid();
        var start = DateTimeOffset.UtcNow.AddDays(4);
        await InsertAppointmentAsync(connection, TenantA, clinician, start, status: status);

        await InsertAppointmentAsync(connection, TenantA, clinician, start);
    }

    [Theory]
    [InlineData("AwaitingPayment")]
    [InlineData("AwaitingConfirmation")]
    [InlineData("Completed")]
    public async Task Blocking_states_hold_the_time(string status)
    {
        await using var connection = await OpenAsAsync(TenantA);
        var clinician = Guid.NewGuid();
        var start = DateTimeOffset.UtcNow.AddDays(5);
        await InsertAppointmentAsync(connection, TenantA, clinician, start, status: status);

        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertAppointmentAsync(connection, TenantA, clinician, start));

        Assert.Equal(PostgresErrorCodes.ExclusionViolation, error.SqlState);
    }

    [Fact]
    public async Task Same_clinician_id_in_two_tenants_does_not_collide()
    {
        var clinician = Guid.NewGuid();
        var start = DateTimeOffset.UtcNow.AddDays(6);
        await using (var a = await OpenAsAsync(TenantA))
        {
            await InsertAppointmentAsync(a, TenantA, clinician, start);
        }

        await using var b = await OpenAsAsync(TenantB);
        await InsertAppointmentAsync(b, TenantB, clinician, start);
    }

    [Fact]
    public async Task Check_constraints_reject_inverted_ranges()
    {
        await using var connection = await OpenAsAsync(TenantA);

        var appointment = await Assert.ThrowsAsync<PostgresException>(() => InsertAppointmentAsync(connection, TenantA, Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(7), -10));
        await using var hour = new NpgsqlCommand(
            "INSERT INTO scheduling.working_hours (id, tenant_id, unit_id, clinician_user_id, weekday, start_time, end_time) VALUES (gen_random_uuid(), @t, gen_random_uuid(), gen_random_uuid(), 1, '12:00', '08:00')",
            connection);
        hour.Parameters.AddWithValue("t", TenantA);
        var range = await Assert.ThrowsAsync<PostgresException>(() => hour.ExecuteNonQueryAsync(Ct));

        Assert.Equal(PostgresErrorCodes.CheckViolation, appointment.SqlState);
        Assert.Equal(PostgresErrorCodes.CheckViolation, range.SqlState);
    }

    [Fact]
    public async Task App_role_cannot_delete_appointments()
    {
        await using var connection = await OpenAsAsync(TenantA);
        await using var delete = new NpgsqlCommand("DELETE FROM scheduling.appointments", connection);

        var error = await Assert.ThrowsAsync<PostgresException>(() => delete.ExecuteNonQueryAsync(Ct));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }
}
