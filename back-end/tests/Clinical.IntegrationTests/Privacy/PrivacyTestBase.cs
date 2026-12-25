using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Patients;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Privacy;
using Clinical.Patients.Registry;

namespace Clinical.IntegrationTests.Privacy;

/// <summary>A data subject: patient record, linked account and a token that already carries the tenant.</summary>
public sealed record Subject(Guid PatientId, Guid UserId, string Email, string Token, Guid TenantId);

public abstract class PrivacyTestBase(ApiFixture api) : PatientsTestBase(api)
{
    protected async Task<Subject> NewLinkedSubjectAsync(Guid tenant, string? name = null, DateOnly? birth = null)
    {
        var userId = Guid.NewGuid();
        var email = await IdentityTestData.InsertUserAsync(Database, userId);
        var admin = await TokenAsync(TeamRole.Admin, tenant);
        var request = new PatientRequest(name ?? "Titular Teste", null, NewCpf(), birth ?? new DateOnly(1985, 3, 14), email, NewMobile(), null, null);
        var patient = await CreateOkAsync(admin, request);
        var secretary = await TokenAsync(TeamRole.Secretary, tenant);
        var link = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{patient.Id}/account-link", secretary, new AccountLinkRequest(email));
        Assert.Equal(HttpStatusCode.OK, link.StatusCode);
        var confirm = await Client.SendAsync(HttpMethod.Post, "/api/me/account-link/confirm", (await Client.LoginOkAsync(email)).AccessToken, new AccountLinkConfirmRequest(await LinkTokenAsync(email)));
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        var session = await Client.LoginOkAsync(email);
        return new Subject(patient.Id, userId, email, session.AccessToken, tenant);
    }

    /// <summary>Token of the last link e-mail queued for this address (read from the outbox, as the e-mail would carry it).</summary>
    protected async Task<string> LinkTokenAsync(string email) =>
        await ScalarAsync<string>(
            "SELECT payload->>'token' FROM notifications.outbox_messages WHERE type = 'patient.account-link' AND payload->>'email' = @e ORDER BY created_at DESC, id DESC LIMIT 1",
            ("e", email));

    protected async Task ExecAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new Npgsql.NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync(Ct);
    }

    protected Guid UnitOf(Guid tenant) => tenant == TenantA ? Database.UnitsOfA[0] : Database.UnitsOfB[0];

    protected async Task InsertEvolutionAsync(Guid tenant, Guid patientId, string text)
    {
        var record = Guid.NewGuid();
        await ExecAsync(
            "INSERT INTO medical_records.medical_records (id, tenant_id, patient_id, unit_id, created_by, created_at) VALUES (@id, @t, @p, @u, @a, now())",
            ("id", record), ("t", tenant), ("p", patientId), ("u", UnitOf(tenant)), ("a", Guid.NewGuid()));
        await ExecAsync(
            "INSERT INTO medical_records.evolutions (id, tenant_id, medical_record_id, text, author_user_id, unit_id, created_at) VALUES (gen_random_uuid(), @t, @r, @text, @a, @u, now())",
            ("t", tenant), ("r", record), ("text", text), ("a", Guid.NewGuid()), ("u", UnitOf(tenant)));
    }

    protected async Task<Guid> InsertAppointmentAsync(Guid tenant, Guid patientId, DateTimeOffset startsAt, string status)
    {
        var id = Guid.NewGuid();
        await ExecAsync(
            "INSERT INTO scheduling.appointments (id, tenant_id, unit_id, clinician_user_id, patient_id, service_id, service_name, starts_at, ends_at, status, created_at, created_by) VALUES (@id, @t, @u, @c, @p, @s, 'Consulta', @starts, @ends, @status, now(), @c)",
            ("id", id), ("t", tenant), ("u", UnitOf(tenant)), ("c", Guid.NewGuid()), ("p", patientId), ("s", Guid.NewGuid()), ("starts", startsAt), ("ends", startsAt.AddMinutes(30)), ("status", status));
        return id;
    }

    protected async Task InsertChargeAsync(Guid tenant, Guid patientId, Guid appointmentId, long cents)
    {
        await ExecAsync(
            "INSERT INTO payments.charges (id, tenant_id, unit_id, appointment_id, patient_id, service_id, service_name, amount_cents, currency, created_at, created_by) VALUES (gen_random_uuid(), @t, @u, @a, @p, gen_random_uuid(), 'Consulta', @c, 'BRL', now(), gen_random_uuid())",
            ("t", tenant), ("u", UnitOf(tenant)), ("a", appointmentId), ("p", patientId), ("c", cents));
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, $"Unexpected {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync(Ct)}");
        return (await response.Content.ReadFromJsonAsync<T>(Ct))!;
    }

    protected async Task<PrivacyRequestResponse> OpenOwnAsync(Subject subject, string type, string? details = null, Guid? onBehalfOf = null)
    {
        var url = onBehalfOf is null ? "/api/me/privacy/requests" : $"/api/me/privacy/requests?patientId={onBehalfOf}";
        var response = await Client.SendAsync(HttpMethod.Post, url, subject.Token, new OpenRequestRequest(type, details));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PrivacyRequestResponse>(Ct))!;
    }
}
