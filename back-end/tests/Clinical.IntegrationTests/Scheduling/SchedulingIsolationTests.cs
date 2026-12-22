using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling.Appointments;
using Clinical.Scheduling.Hours;

namespace Clinical.IntegrationTests.Scheduling;

/// <summary>Tenant A x B on every scheduling endpoint (D-89). B owns the data, A attacks.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class SchedulingIsolationTests(ApiFixture api) : SchedulingTestBase(api)
{
    private sealed record Attack(Scene Victim, Scene Attacker, AppointmentResponse Appointment, ExceptionResponse Exception, DateTimeOffset Start);

    private async Task<Attack> ArrangeAsync()
    {
        var victim = await NewSceneAsync(TenantB);
        var attacker = await NewSceneAsync(TenantA);
        var day = Next(DayOfWeek.Monday);
        var appointment = await BookOkAsync(victim.Secretary.Token, victim, At(day, 9));
        var exception = await ReadAsync<ExceptionResponse>(
            await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", victim.Admin.Token, new ExceptionRequest(victim.Unit, null, UniqueFar(DayOfWeek.Wednesday), null, null, "Holiday")),
            HttpStatusCode.Created);
        return new Attack(victim, attacker, appointment, exception, At(day, 9));
    }

    [Fact]
    public async Task Reading_an_appointment_of_another_org_answers_404()
    {
        var a = await ArrangeAsync();

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments/{a.Appointment.Id}", a.Attacker.Secretary.Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Changing_an_appointment_of_another_org_answers_404_and_changes_nothing()
    {
        var a = await ArrangeAsync();
        var url = $"/api/scheduling/appointments/{a.Appointment.Id}";
        var token = a.Attacker.Admin.Token;

        var responses = new[]
        {
            await PostAsync(token, url + "/confirm"),
            await PostAsync(token, url + "/complete"),
            await PostAsync(token, url + "/no-show"),
            await PostAsync(token, url + "/cancel", new CancelRequest("clinic", "attack")),
            await PostAsync(token, url + "/reschedule", new RescheduleRequest(a.Start.AddHours(1), null)),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal("AwaitingConfirmation", await ScalarAsync<string>("SELECT status FROM scheduling.appointments WHERE id = @id", ("id", a.Appointment.Id)));
        Assert.Equal(a.Start.UtcDateTime, (await ScalarAsync<DateTime>("SELECT starts_at FROM scheduling.appointments WHERE id = @id", ("id", a.Appointment.Id))).ToUniversalTime());
    }

    [Fact]
    public async Task Listing_with_the_unit_of_another_org_answers_404_and_own_lists_stay_disjoint()
    {
        var a = await ArrangeAsync();
        var window = $"from={Iso(a.Start.AddHours(-2))}&to={Iso(a.Start.AddHours(2))}";

        var foreign = await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments?unitId={a.Victim.Unit}&{window}", a.Attacker.Secretary.Token);
        var ownA = await ReadAsync<List<AppointmentResponse>>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments?unitId={a.Attacker.Unit}&{window}", a.Attacker.Secretary.Token));
        var ownB = await ReadAsync<List<AppointmentResponse>>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments?unitId={a.Victim.Unit}&{window}", a.Victim.Secretary.Token));

        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.DoesNotContain(a.Appointment.Id, ownA.Select(x => x.Id));
        Assert.Contains(a.Appointment.Id, ownB.Select(x => x.Id));
    }

    [Fact]
    public async Task Appointments_list_is_isolated_with_the_shared_assertion()
    {
        var a = await ArrangeAsync();
        var mine = await BookOkAsync(a.Attacker.Secretary.Token, a.Attacker, At(Next(DayOfWeek.Monday), 10));
        var tokens = new Dictionary<Guid, (Scene Scene, string Token)> { [TenantA] = (a.Attacker, a.Attacker.Secretary.Token), [TenantB] = (a.Victim, a.Victim.Secretary.Token) };
        var window = $"from={Iso(At(Next(DayOfWeek.Monday), 0))}&to={Iso(At(Next(DayOfWeek.Monday), 23))}";

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant =>
            {
                var (scene, token) = tokens[tenant];
                var list = await ReadAsync<List<AppointmentResponse>>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments?unitId={scene.Unit}&clinicianId={scene.Clinician.UserId}&{window}", token));
                return list.Select(x => x.Id).ToList();
            },
            TenantA,
            [mine.Id],
            TenantB,
            [a.Appointment.Id]);
    }

    [Fact]
    public async Task Hours_and_exceptions_of_another_org_answer_404()
    {
        var a = await ArrangeAsync();
        var token = a.Attacker.Admin.Token;

        var get = await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/working-hours?unitId={a.Victim.Unit}&clinicianId={a.Victim.Clinician.UserId}", token);
        var put = await Client.SendAsync(HttpMethod.Put, "/api/scheduling/working-hours", token, new WorkingHoursRequest(a.Victim.Unit, a.Victim.Clinician.UserId, [new(1, "00:00", "23:00")]));
        var list = await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/exceptions?unitId={a.Victim.Unit}&from={Day(Next(DayOfWeek.Monday))}&to={Day(Next(DayOfWeek.Monday).AddDays(7))}", token);
        var post = await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", token, new ExceptionRequest(a.Victim.Unit, null, Next(DayOfWeek.Monday), null, null, null));
        var delete = await Client.SendAsync(HttpMethod.Delete, $"/api/scheduling/exceptions/{a.Exception.Id}", token);

        Assert.All([get, put, list, post, delete], response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM scheduling.schedule_blocks WHERE id = @id", ("id", a.Exception.Id)));
        Assert.Equal(OfficeWeek.Length, (int)await ScalarAsync<long>("SELECT count(*) FROM scheduling.working_hours WHERE clinician_user_id = @c", ("c", a.Victim.Clinician.UserId)));
    }

    [Fact]
    public async Task Availability_of_another_org_answers_404()
    {
        var a = await ArrangeAsync();

        var response = await AvailabilityAsync(a.Attacker.Secretary.Token, a.Victim, Next(DayOfWeek.Monday), Next(DayOfWeek.Monday));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Booking_with_a_patient_or_service_of_another_org_answers_400()
    {
        var a = await ArrangeAsync();
        var start = At(Next(DayOfWeek.Tuesday), 9);

        var foreignPatient = await Client.SendAsync(HttpMethod.Post, "/api/scheduling/appointments", a.Attacker.Secretary.Token, new CreateAppointmentRequest(a.Attacker.Unit, a.Attacker.Clinician.UserId, a.Victim.PatientId, a.Attacker.ServiceId, start, null));
        var foreignService = await Client.SendAsync(HttpMethod.Post, "/api/scheduling/appointments", a.Attacker.Secretary.Token, new CreateAppointmentRequest(a.Attacker.Unit, a.Attacker.Clinician.UserId, a.Attacker.PatientId, a.Victim.ServiceId, start, null));

        Assert.Equal(HttpStatusCode.BadRequest, foreignPatient.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, foreignService.StatusCode);
    }

    [Fact]
    public async Task Booking_in_a_unit_of_another_org_answers_404_and_writes_nothing()
    {
        var a = await ArrangeAsync();

        var response = await BookAsync(a.Attacker.Secretary.Token, a.Victim, At(Next(DayOfWeek.Tuesday), 9));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM scheduling.appointments WHERE clinician_user_id = @c", ("c", a.Victim.Clinician.UserId)));
    }

    [Fact]
    public async Task Same_clinician_in_two_orgs_does_not_collide_across_orgs()
    {
        var a = await NewSceneAsync(TenantA);
        var multi = a.Clinician.UserId;
        var start = DateTimeOffset.UtcNow.AddDays(20);
        var unitB = Database.UnitsOfB[0];

        await ScalarAsync<long>(
            """
            WITH x AS (
              INSERT INTO scheduling.appointments (id, tenant_id, unit_id, clinician_user_id, patient_id, service_id, service_name, starts_at, ends_at, status, created_at, created_by)
              VALUES (gen_random_uuid(), @a, @ua, @c, gen_random_uuid(), gen_random_uuid(), 'S', @s, @s + interval '1 hour', 'Confirmed', now(), @c),
                     (gen_random_uuid(), @b, @ub, @c, gen_random_uuid(), gen_random_uuid(), 'S', @s, @s + interval '1 hour', 'Confirmed', now(), @c)
              RETURNING 1)
            SELECT count(*) FROM x
            """,
            ("a", TenantA),
            ("ua", a.Unit),
            ("b", TenantB),
            ("ub", unitB),
            ("c", multi),
            ("s", start));
    }
}
