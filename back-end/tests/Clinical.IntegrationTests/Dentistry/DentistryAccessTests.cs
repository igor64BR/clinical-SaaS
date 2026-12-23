using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling.Appointments;

namespace Clinical.IntegrationTests.Dentistry;

/// <summary>Role matrix and RN-23 scope. Every denial is audited twice (generic and clinical trail) and carries no clinical content.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class DentistryAccessTests(ApiFixture api) : DentistryTestBase(api)
{
    private static IReadOnlyList<(HttpMethod Method, string Suffix, object? Body)> PatientRoutes() =>
    [
        (HttpMethod.Get, string.Empty, null),
        (HttpMethod.Get, "/teeth/36/history", null),
        (HttpMethod.Post, "/entries", Batch(Guid.NewGuid(), Condition(36, "caries", "O"))),
        (HttpMethod.Post, $"/entries/{Guid.NewGuid()}/void", new { reason = "x" }),
    ];

    private async Task AssertForbiddenEverywhereAsync(Actor actor, Scene scene)
    {
        var before = await DeniedCountAsync(actor.UserId);
        foreach (var (method, suffix, body) in PatientRoutes())
        {
            var response = await Client.SendAsync(method, OdontogramUrl(scene, suffix), actor.Token, body);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.DoesNotContain("caries", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        }

        var planId = Guid.NewGuid();
        foreach (var (method, suffix, body) in new (HttpMethod, string, object?)[]
        {
            (HttpMethod.Get, string.Empty, null),
            (HttpMethod.Get, $"/{planId}", null),
            (HttpMethod.Post, string.Empty, new { }),
            (HttpMethod.Put, $"/{planId}/items", new { items = Array.Empty<object>() }),
            (HttpMethod.Post, $"/{planId}/activate", new { }),
        })
        {
            var response = await Client.SendAsync(method, PlansUrl(scene, suffix), actor.Token, body);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        var legend = await Client.SendAsync(HttpMethod.Get, "/api/dentistry/legend", actor.Token);
        Assert.Equal(HttpStatusCode.Forbidden, legend.StatusCode);
        Assert.Equal(before + 10, await DeniedCountAsync(actor.UserId));
        Assert.Equal(5L, await ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u AND resource = 'treatment-plan' AND patient_id = @p", ("u", actor.UserId), ("p", scene.PatientId)));
    }

    [Fact]
    public async Task Secretary_is_forbidden_on_every_route_even_with_entries_in_place()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await RecordOkAsync(scene, Condition(36, "caries", "O"));

        await AssertForbiddenEverywhereAsync(scene.Secretary, scene);
        Assert.Equal(4L, await ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u AND resource = 'odontogram' AND patient_id = @p", ("u", scene.Secretary.UserId), ("p", scene.PatientId)));
    }

    [Fact]
    public async Task Admin_is_forbidden_on_every_clinical_route_and_denial_is_on_the_clinical_trail_as_odontogram()
    {
        var (scene, _) = await NewScopedSceneAsync();

        await AssertForbiddenEverywhereAsync(scene.Admin, scene);

        Assert.Equal(4L, await ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u AND resource = 'odontogram' AND patient_id = @p", ("u", scene.Admin.UserId), ("p", scene.PatientId)));
    }

    [Fact]
    public async Task Super_admin_and_patient_without_membership_are_forbidden()
    {
        var (scene, _) = await NewScopedSceneAsync();
        foreach (var platformAdmin in new[] { true, false })
        {
            var (_, email) = await NewUserAsync(platformAdmin);
            var token = (await Client.LoginOkAsync(email)).AccessToken;

            var response = await Client.SendAsync(HttpMethod.Get, OdontogramUrl(scene), token);

            Assert.True(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized, response.StatusCode.ToString());
        }
    }

    [Fact]
    public async Task Anonymous_call_is_unauthorized()
    {
        var (scene, _) = await NewScopedSceneAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync(OdontogramUrl(scene), Ct)).StatusCode);
    }

    [Fact]
    public async Task Clinician_without_any_appointment_with_the_patient_is_forbidden_on_every_route_and_audited()
    {
        var other = await NewSceneAsync(); // patient registered, no appointment

        var read = await GetAsync(other.Clinician.Token, OdontogramUrl(other));
        var history = await GetAsync(other.Clinician.Token, OdontogramUrl(other, "/teeth/36/history"));
        var write = await PostJsonAsync(other.Clinician.Token, OdontogramUrl(other, "/entries"), Batch(Guid.NewGuid(), Condition(36, "caries", "O")));
        var voided = await PostJsonAsync(other.Clinician.Token, OdontogramUrl(other, $"/entries/{Guid.NewGuid()}/void"), new { reason = "x" });
        var plans = await GetAsync(other.Clinician.Token, PlansUrl(other));
        var createPlan = await PostJsonAsync(other.Clinician.Token, PlansUrl(other), new { });

        Assert.All(new[] { read, history, write, voided, plans, createPlan }, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
        Assert.Equal(6L, await ClinicalEventsAsync(other.Clinician.UserId, "denied", other.PatientId));
        Assert.Equal(6L, await DeniedCountAsync(other.Clinician.UserId));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM dentistry.treatment_plans WHERE patient_id = @p", ("p", other.PatientId)));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM dentistry.odontogram_entries WHERE patient_id = @p", ("p", other.PatientId)));
    }

    [Fact]
    public async Task Colleague_of_the_same_unit_reads_and_cancelled_only_appointments_do_not_open_the_odontogram()
    {
        var (scene, appointment) = await NewScopedSceneAsync();
        var colleague = await ActorAsync(TeamRole.Clinician);

        Assert.Equal(HttpStatusCode.OK, (await GetAsync(colleague.Token, OdontogramUrl(scene))).StatusCode);
        (await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{appointment.Id}/cancel", new CancelRequest("patient", "test"))).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync(scene.Clinician.Token, OdontogramUrl(scene))).StatusCode);
    }

    [Fact]
    public async Task Appointment_in_another_unit_does_not_open_the_odontogram_for_a_clinician_of_this_unit()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var (clinicianId, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[1], TeamRole.Clinician));
        var token = (await Client.LoginOkAsync(email)).AccessToken;

        var response = await GetAsync(token, OdontogramUrl(scene));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(1L, await DeniedCountAsync(clinicianId));
    }

    [Fact]
    public async Task Catalog_roles_clinician_reads_admin_manages_secretary_and_clinician_cannot_edit_and_every_denial_is_audited()
    {
        var scene = await NewSceneAsync();
        var procedure = await CreateProcedureOkAsync(scene.Admin);
        var edit = new { name = "x", defaultPrice = 1m };

        var secretaryRead = await GetAsync(scene.Secretary.Token, "/api/dentistry/procedures");
        var clinicianCreate = await Client.SendAsync(HttpMethod.Post, "/api/dentistry/procedures", scene.Clinician.Token, new { code = "C-1", name = "x", defaultPrice = 1m });
        var clinicianEdit = await Client.SendAsync(HttpMethod.Put, $"/api/dentistry/procedures/{procedure.Id}", scene.Clinician.Token, edit);
        var secretaryEdit = await Client.SendAsync(HttpMethod.Put, $"/api/dentistry/procedures/{procedure.Id}", scene.Secretary.Token, edit);

        Assert.Equal(HttpStatusCode.Forbidden, secretaryRead.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, clinicianCreate.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, clinicianEdit.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, secretaryEdit.StatusCode);
        Assert.Equal(2L, await DeniedCountAsync(scene.Clinician.UserId));
        Assert.Equal(2L, await DeniedCountAsync(scene.Secretary.UserId));
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(scene.Clinician.Token, "/api/dentistry/procedures")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync(scene.Admin.Token, "/api/dentistry/procedures")).StatusCode);
    }
}
