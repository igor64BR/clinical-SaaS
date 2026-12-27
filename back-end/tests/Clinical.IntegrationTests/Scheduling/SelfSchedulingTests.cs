using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Payments;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Privacy;
using Clinical.Patients.Registry;
using Clinical.Payments;
using Clinical.Scheduling.Availability;
using Clinical.Scheduling.Policy;
using Clinical.Scheduling.SelfService;
using Npgsql;

namespace Clinical.IntegrationTests.Scheduling;

/// <summary>Per-unit policy and the patient self service routes (RF-AGE-08/09/13, RN-38).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class SelfSchedulingTests(ApiFixture api) : PaymentsTestBase(api)
{
    private sealed record Patient(Guid PatientId, Guid UserId, string Token);

    private static string PolicyUrl(Guid unit) => $"/api/scheduling/units/{unit}/policy";

    private Task<HttpResponseMessage> PutPolicyAsync(string token, Guid unit, string mode, int hours) =>
        Client.SendAsync(HttpMethod.Put, PolicyUrl(unit), token, new UnitPolicyRequest(mode, hours));

    /// <summary>A patient record of the tenant linked to a fresh account. The token carries the tenant and no unit.</summary>
    private async Task<Patient> NewLinkedPatientAsync(Guid tenant)
    {
        var userId = Guid.NewGuid();
        var email = await IdentityTestData.InsertUserAsync(Database, userId);
        var patient = await CreateOkAsync(await TokenAsync(TeamRole.Secretary, tenant), new PatientRequest("Self Patient", null, NewCpf(), new DateOnly(1985, 3, 14), email, NewMobile(), null, null));
        var link = await Client.SendAsync(HttpMethod.Post, $"/api/patients/{patient.Id}/account-link", await TokenAsync(TeamRole.Secretary, tenant), new AccountLinkRequest(email));
        Assert.Equal(HttpStatusCode.OK, link.StatusCode);
        var confirm = await Client.SendAsync(HttpMethod.Post, "/api/me/account-link/confirm", (await Client.LoginOkAsync(email)).AccessToken, new AccountLinkConfirmRequest(await LinkTokenAsync(email)));
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        return new Patient(patient.Id, userId, (await Client.LoginOkAsync(email)).AccessToken);
    }

    private async Task<string> LinkTokenAsync(string email) =>
        await ScalarAsync<string>(
            "SELECT payload->>'token' FROM notifications.outbox_messages WHERE type = 'patient.account-link' AND payload->>'email' = @e ORDER BY created_at DESC, id DESC LIMIT 1",
            ("e", email));

    /// <summary>Units are shared by every test of a tenant, so each scene starts from a unit without a saved policy.</summary>
    private async Task<Scene> NewPolicySceneAsync(Guid? tenant = null)
    {
        var scene = await NewSceneAsync(tenant);
        await ExecuteAsync("DELETE FROM scheduling.unit_policies WHERE unit_id = @u", ("u", scene.Unit));
        return scene;
    }

    private Task<HttpResponseMessage> SelfBookAsync(string token, Scene scene, DateTimeOffset start, Guid? unit = null) =>
        PostAsync(token, "/api/scheduling/me/appointments", new SelfBookRequest(unit ?? scene.Unit, scene.Clinician.UserId, scene.ServiceId, start));

    private async Task SetPolicyAsync(Scene scene, string mode, int hours) =>
        Assert.Equal(HttpStatusCode.OK, (await PutPolicyAsync(scene.Admin.Token, scene.Unit, mode, hours)).StatusCode);

    private Task MoveAppointmentAsync(Guid id, TimeSpan fromNow) =>
        ExecuteAsync("UPDATE scheduling.appointments SET starts_at = now() + @offset, ends_at = now() + @offset + interval '30 minutes' WHERE id = @id", ("offset", fromNow), ("id", id));

    private async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync(Ct);
    }

    [Fact]
    public async Task Policy_defaults_when_no_row_then_admin_saves_and_reads_it()
    {
        var scene = await NewPolicySceneAsync();

        var initial = await ReadAsync<UnitPolicyResponse>(await Client.SendAsync(HttpMethod.Get, PolicyUrl(scene.Unit), scene.Secretary.Token));
        var saved = await ReadAsync<UnitPolicyResponse>(await PutPolicyAsync(scene.Admin.Token, scene.Unit, "Confirmed", 48));
        var again = await ReadAsync<UnitPolicyResponse>(await Client.SendAsync(HttpMethod.Get, PolicyUrl(scene.Unit), scene.Admin.Token));

        Assert.Equal(new UnitPolicyResponse(scene.Unit, "AwaitingConfirmation", 24), initial);
        Assert.Equal(new UnitPolicyResponse(scene.Unit, "Confirmed", 48), saved);
        Assert.Equal(saved, again);
    }

    [Fact]
    public async Task Policy_put_by_secretary_answers_403_and_invalid_values_400()
    {
        var scene = await NewPolicySceneAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await PutPolicyAsync(scene.Secretary.Token, scene.Unit, "Confirmed", 24)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PutPolicyAsync(scene.Admin.Token, scene.Unit, "Confirmed", 169)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PutPolicyAsync(scene.Admin.Token, scene.Unit, "Maybe", 24)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Get, PolicyUrl(Guid.NewGuid()), scene.Admin.Token)).StatusCode);
    }

    [Fact]
    public async Task Policy_of_another_org_answers_404_for_read_and_write()
    {
        var victim = await NewPolicySceneAsync(TenantB);
        var attacker = await NewPolicySceneAsync(TenantA);
        await SetPolicyAsync(victim, "Confirmed", 5);

        var read = await Client.SendAsync(HttpMethod.Get, PolicyUrl(victim.Unit), attacker.Admin.Token);
        var write = await PutPolicyAsync(attacker.Admin.Token, victim.Unit, "AwaitingConfirmation", 99);

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, write.StatusCode);
        Assert.Equal(5, await ScalarAsync<int>("SELECT min_notice_hours FROM scheduling.unit_policies WHERE unit_id = @u", ("u", victim.Unit)));
    }

    [Fact]
    public async Task Self_booking_starts_awaiting_confirmation_by_default_and_confirmed_when_the_unit_says_so()
    {
        var scene = await NewPolicySceneAsync();
        var patient = await NewLinkedPatientAsync(TenantA);
        var day = UniqueFar(DayOfWeek.Monday);

        var byDefault = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(patient.Token, scene, At(day, 9)), HttpStatusCode.Created);
        await SetPolicyAsync(scene, "Confirmed", 24);
        var confirmed = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(patient.Token, scene, At(day, 10)), HttpStatusCode.Created);

        Assert.Equal("AwaitingConfirmation", byDefault.Status);
        Assert.Equal("Confirmed", confirmed.Status);
        Assert.Equal(patient.PatientId, await ScalarAsync<Guid>("SELECT patient_id FROM scheduling.appointments WHERE id = @id", ("id", confirmed.Id)));
        Assert.Equal(patient.UserId, await ScalarAsync<Guid>("SELECT created_by FROM scheduling.appointments WHERE id = @id", ("id", confirmed.Id)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM notifications.outbox_messages WHERE type = 'appointment.created' AND payload::text LIKE '%' || @id || '%'", ("id", confirmed.Id.ToString())));
    }

    [Fact]
    public async Task Patient_routes_answer_403_to_staff_and_404_without_linked_patient()
    {
        var scene = await NewPolicySceneAsync();
        var day = UniqueFar(DayOfWeek.Tuesday);
        var (_, email) = await NewUserAsync(false);
        var unlinked = (await Client.LoginOkAsync(email)).AccessToken;

        var staff = await SelfBookAsync(scene.Secretary.Token, scene, At(day, 9));
        var staffList = await Client.SendAsync(HttpMethod.Get, "/api/scheduling/me/appointments", scene.Secretary.Token);
        var noPatient = await Client.SendAsync(HttpMethod.Get, "/api/scheduling/me/appointments", unlinked);

        Assert.Equal(HttpStatusCode.Forbidden, staff.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, staffList.StatusCode);
        Assert.Contains(noPatient.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.NotFound });
    }

    [Fact]
    public async Task Self_booking_a_taken_slot_answers_409_and_lists_only_own_appointments()
    {
        var scene = await NewPolicySceneAsync();
        var first = await NewLinkedPatientAsync(TenantA);
        var second = await NewLinkedPatientAsync(TenantA);
        var start = At(UniqueFar(DayOfWeek.Wednesday), 9);

        var ok = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(first.Token, scene, start), HttpStatusCode.Created);
        var taken = await SelfBookAsync(second.Token, scene, start);
        var mine = await ReadAsync<List<SelfAppointmentResponse>>(await Client.SendAsync(HttpMethod.Get, "/api/scheduling/me/appointments", first.Token));
        var theirs = await ReadAsync<List<SelfAppointmentResponse>>(await Client.SendAsync(HttpMethod.Get, "/api/scheduling/me/appointments", second.Token));

        Assert.Equal("slot_taken", await CodeOfAsync(taken, HttpStatusCode.Conflict));
        Assert.Equal([ok.Id], mine.Select(x => x.Id));
        Assert.Empty(theirs);
    }

    [Fact]
    public async Task Self_availability_lists_slots_and_drops_a_booked_one()
    {
        var scene = await NewPolicySceneAsync();
        var patient = await NewLinkedPatientAsync(TenantA);
        var day = UniqueFar(DayOfWeek.Thursday);
        var url = $"/api/scheduling/me/availability?unitId={scene.Unit}&clinicianId={scene.Clinician.UserId}&serviceId={scene.ServiceId}&from={Day(day)}&to={Day(day)}";

        var before = await ReadAsync<AvailabilityResponse>(await Client.SendAsync(HttpMethod.Get, url, patient.Token));
        (await SelfBookAsync(patient.Token, scene, At(day, 9))).EnsureSuccessStatusCode();
        var after = await ReadAsync<AvailabilityResponse>(await Client.SendAsync(HttpMethod.Get, url, patient.Token));

        Assert.Contains(At(day, 9), before.Slots.Select(s => s.StartsAt));
        Assert.DoesNotContain(At(day, 9), after.Slots.Select(s => s.StartsAt));
    }

    [Fact]
    public async Task Self_cancel_inside_the_notice_works_and_outside_answers_422_with_code()
    {
        var scene = await NewPolicySceneAsync();
        var patient = await NewLinkedPatientAsync(TenantA);
        var day = UniqueFar(DayOfWeek.Monday);
        var early = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(patient.Token, scene, At(day, 9)), HttpStatusCode.Created);
        var late = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(patient.Token, scene, At(day, 10)), HttpStatusCode.Created);
        await MoveAppointmentAsync(late.Id, TimeSpan.FromHours(3));

        var tooLate = await PostAsync(patient.Token, $"/api/scheduling/me/appointments/{late.Id}/cancel", new SelfCancelRequest("Cannot come"));
        var allowed = await ReadAsync<SelfAppointmentResponse>(await PostAsync(patient.Token, $"/api/scheduling/me/appointments/{early.Id}/cancel", new SelfCancelRequest(null)));

        Assert.Equal(SelfSchedulingEndpoints.NoticeCode, await CodeOfAsync(tooLate, HttpStatusCode.UnprocessableEntity));
        Assert.Equal("CancelledByPatient", allowed.Status);
        Assert.Equal("AwaitingConfirmation", await ScalarAsync<string>("SELECT status FROM scheduling.appointments WHERE id = @id", ("id", late.Id)));
    }

    [Fact]
    public async Task Self_reschedule_outside_the_notice_answers_422_and_a_zero_notice_unit_allows_it()
    {
        var scene = await NewPolicySceneAsync();
        var patient = await NewLinkedPatientAsync(TenantA);
        var day = UniqueFar(DayOfWeek.Friday);
        var booked = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(patient.Token, scene, At(day, 9)), HttpStatusCode.Created);
        await MoveAppointmentAsync(booked.Id, TimeSpan.FromHours(3));
        var url = $"/api/scheduling/me/appointments/{booked.Id}/reschedule";

        var blocked = await PostAsync(patient.Token, url, new SelfRescheduleRequest(At(day, 11)));
        await SetPolicyAsync(scene, "AwaitingConfirmation", 0);
        var moved = await PostAsync(patient.Token, url, new SelfRescheduleRequest(At(day, 11)));

        Assert.Equal(SelfSchedulingEndpoints.NoticeCode, await CodeOfAsync(blocked, HttpStatusCode.UnprocessableEntity));
        Assert.Equal(booked.Id, (await ReadAsync<SelfAppointmentResponse>(moved)).Id);
    }

    [Fact]
    public async Task Self_reschedule_keeps_the_id_and_the_linked_charge()
    {
        var scene = await NewPolicySceneAsync();
        var patient = await NewLinkedPatientAsync(TenantA);
        var day = UniqueFar(DayOfWeek.Monday);
        var booked = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(patient.Token, scene, At(day, 9)), HttpStatusCode.Created);
        await PayOkAsync(scene.Secretary.Token, booked.Id, ServiceCents);

        var moved = await ReadAsync<SelfAppointmentResponse>(await PostAsync(patient.Token, $"/api/scheduling/me/appointments/{booked.Id}/reschedule", new SelfRescheduleRequest(At(day, 11))));
        var charge = await ChargeOkAsync(scene.Secretary.Token, booked.Id);

        Assert.Equal(booked.Id, moved.Id);
        Assert.Equal(At(day, 11), moved.StartsAt);
        Assert.Equal(booked.Id, charge.AppointmentId);
        Assert.Equal(ServiceCents, charge.PaidCents);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM scheduling.appointments WHERE patient_id = @p", ("p", patient.PatientId)));
    }

    [Fact]
    public async Task Another_patients_appointment_answers_404_for_cancel_and_reschedule()
    {
        var scene = await NewPolicySceneAsync();
        var owner = await NewLinkedPatientAsync(TenantA);
        var other = await NewLinkedPatientAsync(TenantA);
        var day = UniqueFar(DayOfWeek.Tuesday);
        var booked = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(owner.Token, scene, At(day, 9)), HttpStatusCode.Created);

        var cancel = await PostAsync(other.Token, $"/api/scheduling/me/appointments/{booked.Id}/cancel", new SelfCancelRequest(null));
        var move = await PostAsync(other.Token, $"/api/scheduling/me/appointments/{booked.Id}/reschedule", new SelfRescheduleRequest(At(day, 11)));

        Assert.Equal(HttpStatusCode.NotFound, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, move.StatusCode);
        Assert.Equal("AwaitingConfirmation", await ScalarAsync<string>("SELECT status FROM scheduling.appointments WHERE id = @id", ("id", booked.Id)));
    }

    [Fact]
    public async Task Self_routes_are_isolated_between_orgs()
    {
        var victim = await NewPolicySceneAsync(TenantB);
        var attacker = await NewPolicySceneAsync(TenantA);
        var victimPatient = await NewLinkedPatientAsync(TenantB);
        var attackerPatient = await NewLinkedPatientAsync(TenantA);
        var day = UniqueFar(DayOfWeek.Wednesday);
        var theirs = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(victimPatient.Token, victim, At(day, 9)), HttpStatusCode.Created);
        var mine = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(attackerPatient.Token, attacker, At(day, 9)), HttpStatusCode.Created);

        var foreignUnit = await SelfBookAsync(attackerPatient.Token, victim, At(day, 10));
        var foreignCancel = await PostAsync(attackerPatient.Token, $"/api/scheduling/me/appointments/{theirs.Id}/cancel", new SelfCancelRequest(null));
        var foreignAvailability = await Client.SendAsync(HttpMethod.Get, $"/api/scheduling/me/availability?unitId={victim.Unit}&clinicianId={victim.Clinician.UserId}&serviceId={victim.ServiceId}&from={Day(day)}&to={Day(day)}", attackerPatient.Token);

        Assert.Equal(HttpStatusCode.NotFound, foreignUnit.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignCancel.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignAvailability.StatusCode);
        var tokens = new Dictionary<Guid, string> { [TenantA] = attackerPatient.Token, [TenantB] = victimPatient.Token };
        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant => (await ReadAsync<List<SelfAppointmentResponse>>(await Client.SendAsync(HttpMethod.Get, "/api/scheduling/me/appointments", tokens[tenant]))).Select(x => x.Id).ToList(),
            TenantA,
            [mine.Id],
            TenantB,
            [theirs.Id]);
    }

    [Fact]
    public async Task Self_options_list_bookable_units_services_and_clinicians_of_the_own_org_only()
    {
        var scene = await NewPolicySceneAsync(TenantA);
        var foreign = await NewPolicySceneAsync(TenantB);
        var patient = await NewLinkedPatientAsync(TenantA);

        var options = await ReadAsync<List<SelfUnitOption>>(await Client.SendAsync(HttpMethod.Get, "/api/scheduling/me/options", patient.Token));
        var staff = await Client.SendAsync(HttpMethod.Get, "/api/scheduling/me/options", scene.Secretary.Token);

        var unit = Assert.Single(options, o => o.Id == scene.Unit);
        var service = Assert.Single(unit.Services, s => s.Id == scene.ServiceId);
        Assert.Contains(service.Clinicians, c => c.Id == scene.Clinician.UserId);
        Assert.DoesNotContain(options, o => o.Id == foreign.Unit);
        Assert.Equal(HttpStatusCode.Forbidden, staff.StatusCode);
    }

    [Fact]
    public async Task Self_appointments_carry_unit_name_and_phone_and_the_422_notice_carries_the_phone()
    {
        var scene = await NewPolicySceneAsync(TenantA);
        var foreign = await NewPolicySceneAsync(TenantB);
        await ExecuteAsync("UPDATE organizations.units SET phone = @p WHERE id = @u", ("p", "2733334444"), ("u", scene.Unit));
        await ExecuteAsync("UPDATE organizations.units SET phone = @p WHERE id = @u", ("p", "1199998888"), ("u", foreign.Unit));
        var patient = await NewLinkedPatientAsync(TenantA);
        var foreignPatient = await NewLinkedPatientAsync(TenantB);
        var day = UniqueFar(DayOfWeek.Thursday);
        var booked = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(patient.Token, scene, At(day, 9)), HttpStatusCode.Created);
        var theirs = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(foreignPatient.Token, foreign, At(day, 9)), HttpStatusCode.Created);
        await MoveAppointmentAsync(booked.Id, TimeSpan.FromHours(3));

        var mine = await ReadAsync<List<SelfAppointmentResponse>>(await Client.SendAsync(HttpMethod.Get, "/api/scheduling/me/appointments", patient.Token));
        var blocked = await PostAsync(patient.Token, $"/api/scheduling/me/appointments/{booked.Id}/cancel", new SelfCancelRequest(null));

        Assert.Equal("2733334444", booked.UnitPhone);
        Assert.Equal("1199998888", theirs.UnitPhone);
        var listed = Assert.Single(mine);
        Assert.Equal(scene.Unit, listed.UnitId);
        Assert.Equal("2733334444", listed.UnitPhone);
        Assert.False(string.IsNullOrEmpty(listed.UnitName));
        Assert.DoesNotContain(mine, a => a.UnitPhone == "1199998888" || a.UnitId == foreign.Unit);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, blocked.StatusCode);
        var body = await blocked.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(Ct);
        Assert.Equal("2733334444", body.GetProperty("unitPhone").GetString());
    }

    [Fact]
    public async Task Self_booking_and_rescheduling_inside_the_notice_window_answer_422()
    {
        var scene = await NewPolicySceneAsync();
        await SetPolicyAsync(scene, "AwaitingConfirmation", 168);
        var patient = await NewLinkedPatientAsync(TenantA);
        var inside = UniqueFar(DayOfWeek.Monday);
        await ExecuteAsync("DELETE FROM scheduling.unit_policies WHERE unit_id = @u", ("u", scene.Unit));
        var booked = await ReadAsync<SelfAppointmentResponse>(await SelfBookAsync(patient.Token, scene, At(inside, 9)), HttpStatusCode.Created);
        await SetPolicyAsync(scene, "AwaitingConfirmation", 168);
        var soon = Next(DayOfWeek.Monday).AddDays(-7 * 2);
        while (At(soon, 9) < DateTimeOffset.UtcNow.AddHours(1) || At(soon, 9) > DateTimeOffset.UtcNow.AddHours(167))
        {
            soon = soon.AddDays(1);
        }

        var book = await SelfBookAsync(patient.Token, scene, At(soon, 9));
        var move = await PostAsync(patient.Token, $"/api/scheduling/me/appointments/{booked.Id}/reschedule", new SelfRescheduleRequest(At(soon, 9)));

        Assert.Equal(SelfSchedulingEndpoints.NoticeCode, await CodeOfAsync(book, HttpStatusCode.UnprocessableEntity));
        Assert.Equal(SelfSchedulingEndpoints.NoticeCode, await CodeOfAsync(move, HttpStatusCode.UnprocessableEntity));
        Assert.Equal(At(inside, 9).UtcDateTime, await ScalarAsync<DateTime>("SELECT starts_at FROM scheduling.appointments WHERE id = @id", ("id", booked.Id)));
    }

    [Fact]
    public async Task Policy_is_editable_in_any_unit_the_admin_administers_and_not_in_other_orgs_or_units()
    {
        var other = UnitsOtherThan(TenantA, UnitOf(TenantA));
        var (_, email) = await NewUserAsync(false, (TenantA, UnitOf(TenantA), TeamRole.Admin), (TenantA, other, TeamRole.Admin));
        var token = (await Client.LoginOkAsync(email)).AccessToken;
        var (_, soloEmail) = await NewUserAsync(false, (TenantA, UnitOf(TenantA), TeamRole.Admin));
        var solo = (await Client.LoginOkAsync(soloEmail)).AccessToken;
        var foreignUnit = UnitOf(TenantB);
        await ExecuteAsync("DELETE FROM scheduling.unit_policies WHERE unit_id = @u", ("u", other));

        var saved = await PutPolicyAsync(token, other, "Confirmed", 12);
        var read = await Client.SendAsync(HttpMethod.Get, PolicyUrl(other), token);
        var notAdminThere = await PutPolicyAsync(solo, other, "Confirmed", 1);
        var foreign = await PutPolicyAsync(token, foreignUnit, "Confirmed", 1);

        Assert.Equal(new UnitPolicyResponse(other, "Confirmed", 12), await ReadAsync<UnitPolicyResponse>(saved));
        Assert.Equal(12, (await ReadAsync<UnitPolicyResponse>(read)).MinNoticeHours);
        Assert.Equal(HttpStatusCode.NotFound, notAdminThere.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(12, await ScalarAsync<int>("SELECT min_notice_hours FROM scheduling.unit_policies WHERE unit_id = @u", ("u", other)));
    }

    private Guid UnitsOtherThan(Guid tenant, Guid unit) =>
        (tenant == TenantA ? Database.UnitsOfA : Database.UnitsOfB).First(id => id != unit);
}
