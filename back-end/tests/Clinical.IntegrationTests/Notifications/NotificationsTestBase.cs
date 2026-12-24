using System.Net;
using System.Net.Http.Json;
using Clinical.IntegrationTests.Payments;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Notifications;
using Clinical.Notifications.Contracts;
using Clinical.Notifications.Delivery;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Clinical.IntegrationTests.Notifications;

public sealed record OutboxRow(string Type, string Status, int Attempts, string? DedupKey, DateTimeOffset DeliverAfter, DateTimeOffset NextAttemptAt, string? LastError, string Payload);

public abstract class NotificationsTestBase(ApiFixture api) : PaymentsTestBase(api)
{
    protected RecordingEmailSender Emails => Api.Emails;

    /// <summary>Gives the patient an address no other test uses, so assertions see only their own mail.</summary>
    protected async Task<string> UniqueEmailAsync(Guid patientId)
    {
        var email = $"patient-{Guid.NewGuid():N}@example.test";
        await ExecuteAsync("UPDATE patients.patients SET email = @e WHERE id = @id", ("e", email), ("id", patientId));
        return email;
    }

    protected Task ClearEmailAsync(Guid patientId) => ExecuteAsync("UPDATE patients.patients SET email = NULL WHERE id = @id", ("id", patientId));

    protected Task LinkAccountAsync(Guid patientId, Guid userId) =>
        ExecuteAsync("UPDATE patients.patients SET user_id = @u WHERE id = @id", ("u", userId), ("id", patientId));

    protected async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync(Ct);
    }

    protected async Task<IReadOnlyList<OutboxRow>> RowsAsync(Guid? patientId = null, Guid? unitId = null, string? type = null)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(
            """
            SELECT type, status, attempts, dedup_key, deliver_after, next_attempt_at, last_error, payload::text
            FROM notifications.outbox_messages
            WHERE (@p::uuid IS NULL OR patient_id = @p) AND (@u::uuid IS NULL OR unit_id = @u) AND (@t::text IS NULL OR type = @t)
            ORDER BY created_at, type, deliver_after
            """,
            connection);
        command.Parameters.AddWithValue("p", (object?)patientId ?? DBNull.Value);
        command.Parameters.AddWithValue("u", (object?)unitId ?? DBNull.Value);
        command.Parameters.AddWithValue("t", (object?)type ?? DBNull.Value);
        var rows = new List<OutboxRow>();
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            rows.Add(new OutboxRow(
                reader.GetString(0), reader.GetString(1), reader.GetInt32(2), reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetFieldValue<DateTimeOffset>(4), reader.GetFieldValue<DateTimeOffset>(5), reader.IsDBNull(6) ? null : reader.GetString(6), reader.GetString(7)));
        }

        return rows;
    }

    /// <summary>A dispatcher with its own clock, so a test can jump ahead without moving the clock of the API.</summary>
    protected OutboxDispatcher DispatcherAt(TestClock clock, int batchSize = 20) =>
        new(Api.Services.GetRequiredService<IServiceScopeFactory>(), clock, Options.Create(new DispatcherOptions { BatchSize = batchSize }), NullLogger<OutboxDispatcher>.Instance);

    protected Task<int> DispatchAsync(TimeSpan? ahead = null) => DispatcherAt(new TestClock { Offset = ahead ?? TimeSpan.Zero }).RunOnceAsync(Ct);

    /// <summary>Enqueues as <c>clinical_app</c> bound to the tenant, the way a producing module does.</summary>
    protected async Task EnqueueAsync(Guid tenant, OutboxMessage message)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.ApiConnectionString);
        await using (var bind = new NpgsqlCommand("SELECT set_config('app.tenant_id', @t, false)", connection))
        {
            bind.Parameters.AddWithValue("t", tenant.ToString());
            await bind.ExecuteNonQueryAsync(Ct);
        }

        await using var transaction = await connection.BeginTransactionAsync(Ct);
        await Api.Services.GetRequiredService<INotificationOutbox>().EnqueueAsync(transaction, tenant, message, Ct);
        await transaction.CommitAsync(Ct);
    }

    protected async Task<int> DiscardAsync(Guid tenant, params string[] keys)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.ApiConnectionString);
        await using (var bind = new NpgsqlCommand("SELECT set_config('app.tenant_id', @t, false)", connection))
        {
            bind.Parameters.AddWithValue("t", tenant.ToString());
            await bind.ExecuteNonQueryAsync(Ct);
        }

        await using var transaction = await connection.BeginTransactionAsync(Ct);
        var discarded = await Api.Services.GetRequiredService<INotificationOutbox>().DiscardAsync(transaction, keys, Ct);
        await transaction.CommitAsync(Ct);
        return discarded;
    }

    protected static OutboxMessage Created(Guid patientId, Guid unit, Guid clinician, DateTimeOffset startsAt, DateTimeOffset? deliverAfter = null, string? dedupKey = null) =>
        new(
            NotificationTypes.AppointmentCreated,
            patientId,
            unit,
            new Dictionary<string, string>
            {
                [NotificationPayload.UnitId] = unit.ToString(),
                [NotificationPayload.ClinicianId] = clinician.ToString(),
                [NotificationPayload.StartsAt] = startsAt.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            },
            deliverAfter,
            dedupKey);

    protected async Task<(Scene Scene, string Email)> NewSceneWithMailAsync(Guid? tenant = null)
    {
        var scene = await NewSceneAsync(tenant);
        return (scene, await UniqueEmailAsync(scene.PatientId));
    }

    protected async Task<T> GetAsync<T>(string token, string url, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var response = await Client.SendAsync(HttpMethod.Get, url, token);
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(Ct))!;
    }
}
