using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Indicators;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Platform;
using Clinical.Scheduling;
using Npgsql;

namespace Clinical.IntegrationTests.Platform;

[Collection(ApiTestGroup.Name)]
public sealed class PlatformIndicatorsTests(ApiFixture api) : IndicatorsTestBase(api)
{
    private const string PlatformUrl = "/api/platform/indicators";

    private static string Period(DateOnly from, DateOnly to, Guid? organization = null) =>
        $"{PlatformUrl}?from={Day(from)}&to={Day(to)}" + (organization is { } id ? $"&organizationId={id}" : string.Empty);

    private async Task<string> SuperAdminTokenAsync()
    {
        var (_, email) = await NewUserAsync(isPlatformAdmin: true);
        return (await Client.LoginOkAsync(email)).AccessToken;
    }

    private async Task<PlatformIndicatorsResponse> OkAsync(string token, string url)
    {
        var response = await Client.SendAsync(HttpMethod.Get, url, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlatformIndicatorsResponse>(Ct))!;
    }

    private async Task SeedPatientsAsync(Scene scene, DateOnly day, int patients)
    {
        for (var i = 0; i < patients; i++)
        {
            await SeedAsync(scene, day, 9 + (i / 2), (i % 2) * 30, AppointmentStatus.Confirmed);
        }
    }

    [Fact]
    public async Task Organization_slice_has_counts_net_revenue_payment_volume_and_dead_integrations()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        var paid = await SeedAsync(scene, day, 9, 0, AppointmentStatus.Completed, paidCents: 10_000);
        var refunded = await SeedAsync(scene, day, 9, 30, AppointmentStatus.Completed, paidCents: 6_000);
        var charge = await ChargeOkAsync(scene.Secretary.Token, refunded);
        (await RefundAsync(scene.Secretary.Token, charge.Payments[0].Id, 1_000)).EnsureSuccessStatusCode();
        await SeedAsync(scene, day, 10, 0, AppointmentStatus.CancelledByPatient);
        await SeedAsync(scene, day, 10, 30, AppointmentStatus.CancelledByClinic);
        await SeedAsync(scene, day, 11, 0, AppointmentStatus.NoShow);
        await SeedAsync(scene, day, 11, 30, AppointmentStatus.Expired);
        await ScalarAsync<long>(
            "WITH moved AS (UPDATE payments.payments SET recorded_at = @at WHERE tenant_id = @t AND charge_id IN (SELECT id FROM payments.charges WHERE appointment_id = ANY(@ids)) RETURNING 1) SELECT count(*) FROM moved",
            ("at", day.ToDateTime(new TimeOnly(15, 0), DateTimeKind.Utc)),
            ("t", scene.Tenant),
            ("ids", new[] { paid, refunded }));
        await InsertOutboxAsync(scene.Tenant, "dead", day);
        await InsertOutboxAsync(scene.Tenant, "dead", day);
        await InsertOutboxAsync(scene.Tenant, "sent", day);
        var token = await SuperAdminTokenAsync();

        var result = await OkAsync(token, Period(day, day.AddDays(1), scene.Tenant));

        var current = result.Current;
        Assert.False(current.Suppressed);
        Assert.Equal((5L, 2L, 1L, 1L, 1L), (current.Scheduled, current.Completed, current.CancelledByPatient, current.CancelledByClinic, current.NoShows));
        Assert.Equal(15_000L, current.NetRevenueCents);
        Assert.Equal((2L, 2L), (current.Payments, current.IntegrationFailures));
        Assert.Equal((day.AddDays(-2), day.AddDays(-1)), (result.Previous.From, result.Previous.To));
        Assert.Equal(0L, result.Previous.Payments);
        Assert.Equal(scene.Tenant, result.OrganizationId);
        Assert.Null(result.ActiveOrganizations);
        Assert.True(result.ActiveUsers >= 3);
    }

    [Fact]
    public async Task Four_patients_are_suppressed_but_payments_and_failures_still_count()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        await SeedPatientsAsync(scene, day, 4);
        await InsertOutboxAsync(scene.Tenant, "dead", day);
        var token = await SuperAdminTokenAsync();

        var result = await OkAsync(token, Period(day, day, scene.Tenant));

        var current = result.Current;
        Assert.True(current.Suppressed);
        Assert.Null(current.Scheduled);
        Assert.Null(current.Completed);
        Assert.Null(current.CancelledByPatient);
        Assert.Null(current.CancelledByClinic);
        Assert.Null(current.NoShows);
        Assert.Null(current.NetRevenueCents);
        Assert.Equal(1L, current.IntegrationFailures);
    }

    [Fact]
    public async Task Five_patients_are_shown()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        await SeedPatientsAsync(scene, day, 5);
        var token = await SuperAdminTokenAsync();

        var result = await OkAsync(token, Period(day, day, scene.Tenant));

        Assert.False(result.Current.Suppressed);
        Assert.Equal(5L, result.Current.Scheduled);
        Assert.Equal(0L, result.Current.NetRevenueCents);
    }

    [Fact]
    public async Task Previous_period_is_suppressed_on_its_own()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        await SeedPatientsAsync(scene, day, 5);
        await SeedAsync(scene, day.AddDays(-1), 9, 0, AppointmentStatus.Completed);
        var token = await SuperAdminTokenAsync();

        var result = await OkAsync(token, Period(day, day, scene.Tenant));

        Assert.False(result.Current.Suppressed);
        Assert.True(result.Previous.Suppressed);
        Assert.Null(result.Previous.Completed);
    }

    [Fact]
    public async Task Organization_slice_never_includes_the_other_organization_and_has_no_patient_ids()
    {
        var sceneA = await NewSceneAsync(TenantA);
        var sceneB = await NewSceneAsync(TenantB);
        var day = FarTuesday();
        await SeedPatientsAsync(sceneA, day, 5);
        await SeedPatientsAsync(sceneB, day, 6);
        await InsertOutboxAsync(TenantB, "dead", day);
        var token = await SuperAdminTokenAsync();

        var ofA = await OkAsync(token, Period(day, day, TenantA));
        var ofB = await OkAsync(token, Period(day, day, TenantB));
        var raw = await (await Client.SendAsync(HttpMethod.Get, Period(day, day, TenantA), token)).Content.ReadAsStringAsync(Ct);

        Assert.Equal((5L, 0L), (ofA.Current.Scheduled, ofA.Current.IntegrationFailures));
        Assert.Equal((6L, 1L), (ofB.Current.Scheduled, ofB.Current.IntegrationFailures));
        Assert.DoesNotContain("patientId", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(sceneA.PatientId.ToString(), raw, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Whole_platform_sums_organizations()
    {
        var sceneA = await NewSceneAsync(TenantA);
        var sceneB = await NewSceneAsync(TenantB);
        var day = FarTuesday();
        await SeedPatientsAsync(sceneA, day, 3);
        await SeedPatientsAsync(sceneB, day, 3);
        var token = await SuperAdminTokenAsync();

        var all = await OkAsync(token, Period(day, day));

        Assert.False(all.Current.Suppressed);
        Assert.Equal(6L, all.Current.Scheduled);
        Assert.Null(all.OrganizationId);
        Assert.True(all.ActiveOrganizations >= 2);
    }

    [Fact]
    public async Task Team_and_patient_get_403_and_the_denial_is_audited()
    {
        var scene = await NewSceneAsync();
        var day = FarTuesday();
        var (_, patientEmail) = await NewUserAsync();
        var patient = (await Client.LoginOkAsync(patientEmail)).AccessToken;

        foreach (var token in new[] { scene.Admin.Token, scene.Clinician.Token, scene.Secretary.Token, patient })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, Period(day, day, scene.Tenant), token)).StatusCode);
        }

        Assert.True(await ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE route LIKE '%platform/indicators%' AND tenant_id = @t", ("t", scene.Tenant)) >= 3);
    }

    [Fact]
    public async Task Unknown_organization_is_404()
    {
        var token = await SuperAdminTokenAsync();
        var day = FarTuesday();

        var response = await Client.SendAsync(HttpMethod.Get, Period(day, day, Guid.NewGuid()), token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_period_is_400()
    {
        var token = await SuperAdminTokenAsync();
        var day = FarTuesday();

        foreach (var url in new[]
        {
            PlatformUrl,
            $"{PlatformUrl}?from={Day(day)}",
            $"{PlatformUrl}?to={Day(day)}",
            Period(day, day.AddDays(-1)),
            Period(day, day.AddDays(366)),
            $"{PlatformUrl}?from=nope&to={Day(day)}",
        })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await Client.SendAsync(HttpMethod.Get, url, token)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Get, Period(day, day.AddDays(365)), token)).StatusCode);
    }

    [Fact]
    public async Task Anonymous_gets_401()
    {
        var day = FarTuesday();

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync(Period(day, day), Ct)).StatusCode);
    }

    [Theory]
    [InlineData("SELECT count(*) FROM notifications.outbox_messages")]
    [InlineData("SELECT count(*) FROM notifications.user_notifications")]
    [InlineData("SELECT patient_id FROM scheduling.appointments")]
    [InlineData("SELECT count(*) FROM patients.patients")]
    [InlineData("SELECT count(*) FROM medical_records.evolutions")]
    [InlineData("SELECT amount_cents FROM payments.payments")]
    public async Task Platform_role_still_cannot_read_notifications_or_clinical_tables(string sql)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.PlatformConnectionString);
        await using var command = new NpgsqlCommand(sql, connection);

        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteScalarAsync(Ct));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact]
    public async Task Platform_role_executes_the_functions_and_the_app_role_does_not()
    {
        const string sql = "SELECT platform.integration_failures(now() - interval '1 day', now(), NULL)";
        await using (var platform = await TenantDatabaseFixture.OpenAsync(Database.PlatformConnectionString))
        await using (var command = new NpgsqlCommand(sql, platform))
        {
            Assert.True((long)(await command.ExecuteScalarAsync(Ct))! >= 0);
        }

        await using var app = await TenantDatabaseFixture.OpenAsync(Database.ApiConnectionString);
        await using var denied = new NpgsqlCommand(sql, app);
        var error = await Assert.ThrowsAsync<PostgresException>(() => denied.ExecuteScalarAsync(Ct));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    private Task<long> InsertOutboxAsync(Guid tenant, string status, DateOnly day) =>
        ScalarAsync<long>(
            "WITH added AS (INSERT INTO notifications.outbox_messages (id, tenant_id, type, payload, deliver_after, next_attempt_at, status, attempts, created_at, processed_at) VALUES (gen_random_uuid(), @t, 'appointment.created', '{}', @at, @at, @s, 5, @at, @at) RETURNING 1) SELECT count(*) FROM added",
            ("t", tenant),
            ("s", status),
            ("at", day.ToDateTime(new TimeOnly(15, 0), DateTimeKind.Utc)));
}
