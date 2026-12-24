using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling.Appointments;

namespace Clinical.IntegrationTests.Scheduling;

[Collection(ApiTestGroup.Name)]
public sealed class SchedulingAppointmentTests(ApiFixture api) : SchedulingTestBase(api)
{
    private static readonly HttpStatusCode[] CreatedOrConflict = [HttpStatusCode.Created, HttpStatusCode.Conflict];
    private static readonly HttpStatusCode[] OkOrConflict = [HttpStatusCode.OK, HttpStatusCode.Conflict];
    private static readonly string[] ConfirmedOrCancelled = ["Confirmed", "CancelledByClinic"];

    [Fact]
    public async Task Secretary_books_an_appointment_with_patient_registry_data_only()
    {
        var scene = await NewSceneAsync(minutes: 45);
        var start = At(Next(DayOfWeek.Tuesday), 9);

        var created = await BookOkAsync(scene.Secretary.Token, scene, start);

        Assert.Equal(("AwaitingConfirmation", start, start.AddMinutes(45)), (created.Status, created.StartsAt, created.EndsAt));
        Assert.Equal(scene.PatientId, created.Patient.Id);
        Assert.Equal("Maria Souza", created.Patient.FullName);
        Assert.StartsWith("+55", created.Patient.Mobile, StringComparison.Ordinal);
        var read = await ReadAsync<AppointmentResponse>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments/{created.Id}", scene.Clinician.Token));
        Assert.Equal(created, read);
    }

    [Fact]
    public async Task Confirmed_flag_books_straight_into_confirmed()
    {
        var scene = await NewSceneAsync();

        var created = await BookOkAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Tuesday), 9), confirmed: true);

        Assert.Equal("Confirmed", created.Status);
    }

    [Fact]
    public async Task Overlapping_appointment_answers_409_and_adjacent_is_allowed()
    {
        var scene = await NewSceneAsync();
        var day = Next(DayOfWeek.Monday);
        await BookOkAsync(scene.Secretary.Token, scene, At(day, 9));

        Assert.Equal("slot_taken", await CodeOfAsync(await BookAsync(scene.Secretary.Token, scene, At(day, 9, 15)), HttpStatusCode.Conflict));
        Assert.Equal("slot_taken", await CodeOfAsync(await BookAsync(scene.Secretary.Token, scene, At(day, 9)), HttpStatusCode.Conflict));
        await BookOkAsync(scene.Secretary.Token, scene, At(day, 9, 30));
        await BookOkAsync(scene.Secretary.Token, scene, At(day, 8, 30));
    }

    [Fact]
    public async Task Cancelled_appointment_frees_the_time()
    {
        var scene = await NewSceneAsync();
        var start = At(Next(DayOfWeek.Monday), 10);
        var first = await BookOkAsync(scene.Secretary.Token, scene, start);

        var cancelled = await ReadAsync<AppointmentResponse>(await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{first.Id}/cancel", new CancelRequest("clinic", "Clinician is ill")));
        await BookOkAsync(scene.Secretary.Token, scene, start);

        Assert.Equal(("CancelledByClinic", "Clinician is ill"), (cancelled.Status, cancelled.CancelReason));
    }

    [Fact]
    public async Task Booking_outside_working_time_or_on_a_day_off_answers_409()
    {
        var scene = await NewSceneAsync();
        var monday = UniqueFar(DayOfWeek.Monday);
        (await Client.SendAsync(HttpMethod.Post, "/api/scheduling/exceptions", scene.Admin.Token, new Clinical.Scheduling.Hours.ExceptionRequest(scene.Unit, null, monday.AddDays(1), null, null, "Holiday"))).EnsureSuccessStatusCode();

        foreach (var start in new[] { At(monday, 7, 30), At(monday, 11, 45), At(monday, 12), At(monday, 18), At(monday.AddDays(-1), 9), At(monday.AddDays(1), 9) })
        {
            Assert.Equal("outside_working_time", await CodeOfAsync(await BookAsync(scene.Secretary.Token, scene, start), HttpStatusCode.Conflict));
        }
    }

    [Fact]
    public async Task Booking_in_the_past_or_with_missing_fields_answers_400()
    {
        var scene = await NewSceneAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await BookAsync(scene.Secretary.Token, scene, DateTimeOffset.UtcNow.AddHours(-1))).StatusCode);
        var empty = await Client.SendAsync(HttpMethod.Post, "/api/scheduling/appointments", scene.Secretary.Token, new CreateAppointmentRequest(null, null, null, null, null, null));
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
    }

    [Fact]
    public async Task Unknown_patient_or_service_answers_400()
    {
        var scene = await NewSceneAsync();
        var start = At(Next(DayOfWeek.Monday), 9);

        var patient = await Client.SendAsync(HttpMethod.Post, "/api/scheduling/appointments", scene.Secretary.Token, new CreateAppointmentRequest(scene.Unit, scene.Clinician.UserId, Guid.NewGuid(), scene.ServiceId, start, null));
        var service = await Client.SendAsync(HttpMethod.Post, "/api/scheduling/appointments", scene.Secretary.Token, new CreateAppointmentRequest(scene.Unit, scene.Clinician.UserId, scene.PatientId, Guid.NewGuid(), start, null));

        Assert.Equal(HttpStatusCode.BadRequest, patient.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, service.StatusCode);
    }

    [Fact]
    public async Task Clinician_not_enabled_for_the_service_cannot_be_booked()
    {
        var scene = await NewSceneAsync();
        var other = await ActorAsync(TeamRole.Clinician);
        (await PutHoursAsync(scene.Admin.Token, scene, OfficeWeek, other.UserId)).EnsureSuccessStatusCode();

        var response = await BookAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Monday), 9), other.UserId);

        Assert.Equal("clinician_not_enabled", await CodeOfAsync(response, HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Enabled_user_who_is_not_a_clinician_of_the_unit_cannot_be_booked()
    {
        var scene = await NewSceneAsync();
        var secretary = scene.Secretary.UserId;
        (await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{scene.ServiceId}/clinicians", scene.Admin.Token, new Clinical.Catalog.Services.ClinicianSetRequest(scene.Unit, [scene.Clinician.UserId, secretary]))).EnsureSuccessStatusCode();

        var response = await BookAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Monday), 9), secretary);

        Assert.Equal("clinician_not_enabled", await CodeOfAsync(response, HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Clinician_books_only_the_own_agenda()
    {
        var scene = await NewSceneAsync();
        var colleague = await ActorAsync(TeamRole.Clinician);
        var start = At(Next(DayOfWeek.Monday), 9);

        var own = await BookAsync(scene.Clinician.Token, scene, start);
        var other = await BookAsync(colleague.Token, scene, start.AddHours(1));

        Assert.Equal(HttpStatusCode.Created, own.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, other.StatusCode);
    }

    [Fact]
    public async Task Clinician_cannot_change_an_appointment_of_a_colleague_but_can_read_it()
    {
        var scene = await NewSceneAsync();
        var colleague = await ActorAsync(TeamRole.Clinician);
        var created = await BookOkAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Monday), 9));

        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments/{created.Id}", colleague.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostAsync(colleague.Token, $"/api/scheduling/appointments/{created.Id}/confirm")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostAsync(colleague.Token, $"/api/scheduling/appointments/{created.Id}/cancel", new CancelRequest("clinic", "x"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostAsync(colleague.Token, $"/api/scheduling/appointments/{created.Id}/reschedule", new RescheduleRequest(At(Next(DayOfWeek.Monday), 10), null))).StatusCode);
    }

    [Fact]
    public async Task Confirm_then_reschedule_keeps_the_status_and_moves_the_time()
    {
        var scene = await NewSceneAsync();
        var day = Next(DayOfWeek.Wednesday);
        var created = await BookOkAsync(scene.Secretary.Token, scene, At(day, 9));
        var confirmed = await ReadAsync<AppointmentResponse>(await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{created.Id}/confirm"));

        var moved = await ReadAsync<AppointmentResponse>(await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{created.Id}/reschedule", new RescheduleRequest(At(day, 15), null)));

        Assert.Equal("Confirmed", confirmed.Status);
        Assert.Equal(("Confirmed", At(day, 15), At(day, 15, 30)), (moved.Status, moved.StartsAt, moved.EndsAt));
        Assert.Contains(At(day, 9), await SlotStartsAsync(scene.Secretary.Token, scene, day, day));
    }

    [Fact]
    public async Task Reschedule_onto_another_appointment_answers_409_and_changes_nothing()
    {
        var scene = await NewSceneAsync();
        var day = Next(DayOfWeek.Wednesday);
        var first = await BookOkAsync(scene.Secretary.Token, scene, At(day, 9));
        await BookOkAsync(scene.Secretary.Token, scene, At(day, 10));

        var response = await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{first.Id}/reschedule", new RescheduleRequest(At(day, 10), null));

        Assert.Equal("slot_taken", await CodeOfAsync(response, HttpStatusCode.Conflict));
        var after = await ReadAsync<AppointmentResponse>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments/{first.Id}", scene.Secretary.Token));
        Assert.Equal(At(day, 9), after.StartsAt);
    }

    [Fact]
    public async Task Reschedule_to_another_enabled_clinician_moves_the_appointment()
    {
        var scene = await NewSceneAsync();
        var other = await ActorAsync(TeamRole.Clinician);
        (await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{scene.ServiceId}/clinicians", scene.Admin.Token, new Clinical.Catalog.Services.ClinicianSetRequest(scene.Unit, [scene.Clinician.UserId, other.UserId]))).EnsureSuccessStatusCode();
        (await PutHoursAsync(scene.Admin.Token, scene, OfficeWeek, other.UserId)).EnsureSuccessStatusCode();
        var day = Next(DayOfWeek.Wednesday);
        var created = await BookOkAsync(scene.Secretary.Token, scene, At(day, 9));

        var moved = await ReadAsync<AppointmentResponse>(await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{created.Id}/reschedule", new RescheduleRequest(At(day, 9), other.UserId)));

        Assert.Equal(other.UserId, moved.ClinicianId);
    }

    [Fact]
    public async Task Complete_and_no_show_need_a_confirmed_appointment_that_already_started()
    {
        var scene = await NewSceneAsync();
        var created = await BookOkAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Monday), 9));
        var url = $"/api/scheduling/appointments/{created.Id}";

        Assert.Equal("invalid_transition", await CodeOfAsync(await PostAsync(scene.Clinician.Token, url + "/complete"), HttpStatusCode.Conflict));
        (await PostAsync(scene.Clinician.Token, url + "/confirm")).EnsureSuccessStatusCode();
        Assert.Equal("too_early", await CodeOfAsync(await PostAsync(scene.Clinician.Token, url + "/complete"), HttpStatusCode.Conflict));
        Assert.Equal("too_early", await CodeOfAsync(await PostAsync(scene.Clinician.Token, url + "/no-show"), HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Complete_and_no_show_work_once_the_appointment_started()
    {
        var scene = await NewSceneAsync();
        var start = DateTimeOffset.UtcNow.AddHours(-5);
        var done = await InsertAppointmentAsync(scene, start, "Confirmed");
        var absent = await InsertAppointmentAsync(scene, start.AddHours(-2), "Confirmed");

        var completed = await ReadAsync<AppointmentResponse>(await PostAsync(scene.Clinician.Token, $"/api/scheduling/appointments/{done}/complete"));
        var noShow = await ReadAsync<AppointmentResponse>(await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{absent}/no-show"));

        Assert.Equal(("Completed", "NoShow"), (completed.Status, noShow.Status));
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(scene.Clinician.Token, $"/api/scheduling/appointments/{done}/no-show")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{done}/cancel", new CancelRequest("clinic", "x"))).StatusCode);
    }

    private async Task<Guid> InsertAppointmentAsync(Scene scene, DateTimeOffset start, string status)
    {
        var id = Guid.NewGuid();
        await ScalarAsync<long>(
            """
            WITH inserted AS (
              INSERT INTO scheduling.appointments (id, tenant_id, unit_id, clinician_user_id, patient_id, service_id, service_name, starts_at, ends_at, status, created_at, created_by)
              VALUES (@id, @tenant, @unit, @clinician, @patient, @service, 'Seeded', @start, @start + interval '30 minutes', @status, now(), @clinician)
              RETURNING 1)
            SELECT count(*) FROM inserted
            """,
            ("id", id),
            ("tenant", scene.Tenant),
            ("unit", scene.Unit),
            ("clinician", scene.Clinician.UserId),
            ("patient", scene.PatientId),
            ("service", scene.ServiceId),
            ("start", start),
            ("status", status));
        return id;
    }

    [Fact]
    public async Task Cancelled_appointment_cannot_be_completed_confirmed_or_rescheduled()
    {
        var scene = await NewSceneAsync();
        var day = Next(DayOfWeek.Monday);
        var created = await BookOkAsync(scene.Secretary.Token, scene, At(day, 9));
        var url = $"/api/scheduling/appointments/{created.Id}";
        (await PostAsync(scene.Secretary.Token, url + "/cancel", new CancelRequest("patient", "Travelling"))).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(scene.Secretary.Token, url + "/complete")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(scene.Secretary.Token, url + "/confirm")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(scene.Secretary.Token, url + "/reschedule", new RescheduleRequest(At(day, 10), null))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(scene.Secretary.Token, url + "/cancel", new CancelRequest("clinic", "again"))).StatusCode);
    }

    [Fact]
    public async Task Cancel_needs_a_reason_and_a_known_party()
    {
        var scene = await NewSceneAsync();
        var created = await BookOkAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Monday), 9));
        var url = $"/api/scheduling/appointments/{created.Id}/cancel";

        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(scene.Secretary.Token, url, new CancelRequest("clinic", " "))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(scene.Secretary.Token, url, new CancelRequest(null, "reason"))).StatusCode);
    }

    [Fact]
    public async Task List_returns_the_window_ordered_without_cancelled_unless_asked()
    {
        var scene = await NewSceneAsync();
        var day = Next(DayOfWeek.Thursday);
        var late = await BookOkAsync(scene.Secretary.Token, scene, At(day, 15));
        var early = await BookOkAsync(scene.Secretary.Token, scene, At(day, 9));
        var gone = await BookOkAsync(scene.Secretary.Token, scene, At(day, 10));
        var outside = await BookOkAsync(scene.Secretary.Token, scene, At(day.AddDays(1), 9));
        (await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{gone.Id}/cancel", new CancelRequest("clinic", "x"))).EnsureSuccessStatusCode();
        var window = $"unitId={scene.Unit}&clinicianId={scene.Clinician.UserId}&from={Iso(At(day, 0))}&to={Iso(At(day.AddDays(1), 0))}";

        var list = await ReadAsync<List<AppointmentResponse>>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments?{window}", scene.Clinician.Token));
        var all = await ReadAsync<List<AppointmentResponse>>(await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments?{window}&includeCancelled=true", scene.Clinician.Token));

        Assert.Equal([early.Id, late.Id], list.Select(a => a.Id));
        Assert.Equal([early.Id, gone.Id, late.Id], all.Select(a => a.Id));
        Assert.DoesNotContain(outside.Id, all.Select(a => a.Id));
    }

    [Fact]
    public async Task List_window_is_bounded()
    {
        var scene = await NewSceneAsync();
        var from = At(Next(DayOfWeek.Monday), 0);

        var tooLong = await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments?unitId={scene.Unit}&from={Iso(from)}&to={Iso(from.AddDays(40))}", scene.Secretary.Token);
        var inverted = await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments?unitId={scene.Unit}&from={Iso(from)}&to={Iso(from.AddDays(-1))}", scene.Secretary.Token);

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, inverted.StatusCode);
    }

    [Fact]
    public async Task User_without_team_role_is_denied_and_the_denial_is_audited()
    {
        var (userId, email) = await NewUserAsync();
        var token = (await Client.LoginOkAsync(email)).AccessToken;

        var response = await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/appointments?unitId={Database.UnitsOfA[0]}&from={Iso(DateTimeOffset.UtcNow)}&to={Iso(DateTimeOffset.UtcNow.AddDays(1))}", token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u AND permission = 'scheduling.read'", ("u", userId)));
    }

    [Fact]
    public async Task Concurrent_bookings_of_the_same_slot_produce_exactly_one_winner()
    {
        var scene = await NewSceneAsync();
        var start = At(Next(DayOfWeek.Tuesday), 9);

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => BookAsync(scene.Secretary.Token, scene, start)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM scheduling.appointments WHERE clinician_user_id = @c", ("c", scene.Clinician.UserId)));
    }

    [Fact]
    public async Task Concurrent_overlapping_bookings_never_overlap_in_the_database()
    {
        var scene = await NewSceneAsync();
        var day = Next(DayOfWeek.Tuesday);

        var responses = await Task.WhenAll(Enumerable.Range(0, 16).Select(i => BookAsync(scene.Secretary.Token, scene, At(day, 9, i * 3))));

        Assert.All(responses, r => Assert.Contains(r.StatusCode, CreatedOrConflict));
        Assert.Equal(0L, await ScalarAsync<long>(
            """
            SELECT count(*) FROM scheduling.appointments a JOIN scheduling.appointments b
              ON a.clinician_user_id = b.clinician_user_id AND a.id < b.id AND a.starts_at < b.ends_at AND b.starts_at < a.ends_at
            WHERE a.clinician_user_id = @c
            """,
            ("c", scene.Clinician.UserId)));
    }

    [Fact]
    public async Task Concurrent_confirm_and_cancel_end_in_one_consistent_state()
    {
        var scene = await NewSceneAsync();
        var created = await BookOkAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Friday), 9));
        var url = $"/api/scheduling/appointments/{created.Id}";

        var responses = await Task.WhenAll(
            PostAsync(scene.Secretary.Token, url + "/confirm"),
            PostAsync(scene.Secretary.Token, url + "/cancel", new CancelRequest("clinic", "x")));

        Assert.All(responses, r => Assert.Contains(r.StatusCode, OkOrConflict));
        var final = await ReadAsync<AppointmentResponse>(await Client.SendAsync(HttpMethod.Get, url, scene.Secretary.Token));
        Assert.Contains(final.Status, ConfirmedOrCancelled);
    }
}
