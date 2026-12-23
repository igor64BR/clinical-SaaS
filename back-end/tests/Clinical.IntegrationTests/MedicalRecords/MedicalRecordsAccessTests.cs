using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling.Appointments;

namespace Clinical.IntegrationTests.MedicalRecords;

/// <summary>Role matrix and RN-23 scope. Every denial is audited and carries no clinical content.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class MedicalRecordsAccessTests(ApiFixture api) : MedicalRecordsTestBase(api)
{
    private static IReadOnlyList<(HttpMethod Method, string Suffix, object? Body)> Routes(Guid evolutionId) =>
    [
        (HttpMethod.Get, string.Empty, null),
        (HttpMethod.Get, "/anamnesis/versions", null),
        (HttpMethod.Get, "/evolutions", null),
        (HttpMethod.Get, $"/evolutions/{evolutionId}", null),
        (HttpMethod.Post, "/anamnesis", new { answers = ValidAnswers }),
        (HttpMethod.Post, "/evolutions", new { text = "x" }),
        (HttpMethod.Post, $"/evolutions/{evolutionId}/addenda", new { reason = "r", text = "t" }),
    ];

    private async Task AssertForbiddenEverywhereAsync(Actor actor, Scene scene)
    {
        var before = await DeniedCountAsync(actor.UserId);
        foreach (var (method, suffix, body) in Routes(Guid.NewGuid()))
        {
            var response = await Client.SendAsync(method, Url(scene, suffix), actor.Token, body);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.DoesNotContain("Penicillin", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        }

        var template = await Client.SendAsync(HttpMethod.Get, "/api/medical-records/templates/anamnesis", actor.Token);
        Assert.Equal(HttpStatusCode.Forbidden, template.StatusCode);
        Assert.Equal(before + 8, await DeniedCountAsync(actor.UserId));
    }

    [Fact]
    public async Task Secretary_is_forbidden_on_every_route_even_with_a_record_in_place()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await AnamnesisOkAsync(scene.Clinician.Token, scene);

        await AssertForbiddenEverywhereAsync(scene.Secretary, scene);
    }

    [Fact]
    public async Task Admin_is_forbidden_on_every_route()
    {
        var (scene, _) = await NewScopedSceneAsync();

        await AssertForbiddenEverywhereAsync(scene.Admin, scene);
    }

    [Fact]
    public async Task Super_admin_and_patient_without_membership_are_forbidden()
    {
        var (scene, _) = await NewScopedSceneAsync();
        foreach (var platformAdmin in new[] { true, false })
        {
            var (_, email) = await NewUserAsync(platformAdmin);
            var token = (await Client.LoginOkAsync(email)).AccessToken;

            var response = await Client.SendAsync(HttpMethod.Get, Url(scene), token);

            Assert.True(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized, response.StatusCode.ToString());
        }
    }

    [Fact]
    public async Task Anonymous_call_is_unauthorized()
    {
        var (scene, _) = await NewScopedSceneAsync();

        var response = await Client.GetAsync(Url(scene), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Clinician_without_any_appointment_with_the_patient_is_forbidden_on_every_route_and_audited()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var stranger = await ActorAsync(TeamRole.Clinician);
        var other = await NewSceneAsync(); // patient registered, no appointment
        await AnamnesisOkAsync(scene.Clinician.Token, scene);

        // Scope is the active unit (Gate 1): a colleague of the same unit reads; a clinician whose patient never booked in the unit does not.
        var colleague = await GetAsync(stranger.Token, Url(scene));
        var noAppointment = await GetAsync(other.Clinician.Token, Url(other));
        var write = await PostJsonAsync(other.Clinician.Token, Url(other, "/evolutions"), new { text = "x" });

        Assert.Equal(HttpStatusCode.OK, colleague.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, noAppointment.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
        Assert.Equal(2L, await ClinicalEventsAsync(other.Clinician.UserId, "denied", other.PatientId));
        Assert.Equal(2L, await DeniedCountAsync(other.Clinician.UserId));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM medical_records.medical_records WHERE patient_id = @p", ("p", other.PatientId)));
    }

    [Fact]
    public async Task Only_cancelled_appointments_do_not_open_the_record()
    {
        var (scene, appointment) = await NewScopedSceneAsync();
        (await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{appointment.Id}/cancel", new CancelRequest("patient", "test"))).EnsureSuccessStatusCode();

        var response = await GetAsync(scene.Clinician.Token, Url(scene));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(1L, await ClinicalEventsAsync(scene.Clinician.UserId, "denied", scene.PatientId));
    }

    [Fact]
    public async Task Appointment_in_another_unit_does_not_open_the_record_for_a_clinician_of_this_unit()
    {
        var scene = await NewSceneAsync();
        var otherUnit = Database.UnitsOfA[1];
        var (clinicianId, email) = await NewUserAsync(false, (TenantA, otherUnit, TeamRole.Clinician));
        var token = (await Client.LoginOkAsync(email)).AccessToken;

        var response = await GetAsync(token, Url(scene));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(1L, await DeniedCountAsync(clinicianId));
    }
}
