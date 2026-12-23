using System.Net;
using Clinical.IntegrationTests.Support;
using Clinical.MedicalRecords;
using Clinical.Scheduling.Appointments;

namespace Clinical.IntegrationTests.MedicalRecords;

[Collection(ApiTestGroup.Name)]
public sealed class MedicalRecordsEndpointTests(ApiFixture api) : MedicalRecordsTestBase(api)
{
    private static readonly string[] FluOnly = ["flu"];
    private static readonly int[] ArrayAnswers = [1];

    [Fact]
    public async Task Record_of_a_patient_without_writes_is_empty_and_has_no_id_yet()
    {
        var (scene, _) = await NewScopedSceneAsync();

        var record = await ReadAsync<MedicalRecordResponse>(await GetAsync(scene.Clinician.Token, Url(scene)));

        Assert.Null(record.Id);
        Assert.Null(record.Anamnesis);
        Assert.Empty(record.Alerts);
        Assert.Empty(record.Evolutions.Items);
        Assert.Equal("Maria Souza", record.PatientName);
    }

    [Fact]
    public async Task Second_anamnesis_becomes_current_and_the_first_stays_listed()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var token = scene.Clinician.Token;

        var first = await AnamnesisOkAsync(token, scene);
        var second = await AnamnesisOkAsync(token, scene, new Dictionary<string, object> { ["chief-complaint"] = "Gum bleeding" });

        var record = await ReadAsync<MedicalRecordResponse>(await GetAsync(token, Url(scene)));
        var versions = await ReadAsync<List<AnamnesisVersionResponse>>(await GetAsync(token, Url(scene, "/anamnesis/versions")));
        Assert.Equal((1, 2), (first.Version, second.Version));
        Assert.Equal(2, record.Anamnesis!.Version);
        Assert.Equal([2, 1], versions.Select(v => v.Version));
        Assert.Equal("Penicillin", versions[1].Answers.GetProperty("allergies").GetString());
        Assert.Equal("provisional-1", first.TemplateVersion);
    }

    [Fact]
    public async Task Current_anamnesis_alerts_come_first_with_allergy_and_free_text()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await AnamnesisOkAsync(scene.Clinician.Token, scene, note: "Fainting history");

        var record = await ReadAsync<MedicalRecordResponse>(await GetAsync(scene.Clinician.Token, Url(scene)));

        Assert.Contains(record.Alerts, a => a is { Source: "anamnesis", Key: "allergies", Value: "Penicillin" });
        Assert.Contains(record.Alerts, a => a is { Source: "anamnesis", Key: "systemic-conditions", Value: "diabetes" });
        Assert.DoesNotContain(record.Alerts, a => a.Key == "uses-anticoagulant");
        Assert.Contains(record.Alerts, a => a is { Source: "free-text", Value: "Fainting history" });
    }

    [Fact]
    public async Task Anamnesis_is_validated_against_the_template()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var token = scene.Clinician.Token;
        var url = Url(scene, "/anamnesis");

        var missing = await PostJsonAsync(token, url, new { answers = new Dictionary<string, object> { ["allergies"] = "None" } });
        var unknown = await PostJsonAsync(token, url, new { answers = new Dictionary<string, object> { ["chief-complaint"] = "x", ["nope"] = 1 } });
        var badOption = await PostJsonAsync(token, url, new { answers = new Dictionary<string, object> { ["chief-complaint"] = "x", ["systemic-conditions"] = FluOnly } });
        var badType = await PostJsonAsync(token, url, new { answers = new Dictionary<string, object> { ["chief-complaint"] = "x", ["smoker"] = "yes" } });
        var notObject = await PostJsonAsync(token, url, new { answers = ArrayAnswers });
        var longNote = await PostJsonAsync(token, url, new { answers = ValidAnswers, alertNote = new string('x', 301) });

        Assert.All([missing, unknown, badOption, badType, notObject, longNote], r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        var record = await ReadAsync<MedicalRecordResponse>(await GetAsync(token, Url(scene)));
        Assert.Null(record.Anamnesis);
    }

    [Fact]
    public async Task Evolutions_are_listed_newest_first_with_paging_and_addenda()
    {
        var (scene, appointment) = await NewScopedSceneAsync();
        var token = scene.Clinician.Token;
        var first = await EvolutionOkAsync(token, scene, "First note", appointment.Id);
        await EvolutionOkAsync(token, scene, "Second note");
        await EvolutionOkAsync(token, scene, "Third note");
        var addendum = await ReadAsync<AddendumResponse>(
            await PostJsonAsync(token, Url(scene, $"/evolutions/{first.Id}/addenda"), new { reason = "Wrong tooth", text = "It was tooth 46." }),
            HttpStatusCode.Created);

        var page1 = (await ReadAsync<MedicalRecordResponse>(await GetAsync(token, Url(scene) + "?pageSize=2"))).Evolutions;
        var page2 = (await ReadAsync<MedicalRecordResponse>(await GetAsync(token, Url(scene) + "?pageSize=2&page=2"))).Evolutions;

        Assert.Equal(3, page1.Total);
        Assert.Equal(["Third note", "Second note"], page1.Items.Select(e => e.Text));
        var oldest = Assert.Single(page2.Items);
        Assert.Equal((first.Id, appointment.Id), (oldest.Id, oldest.AppointmentId));
        Assert.Equal(addendum.Id, Assert.Single(oldest.Addenda).Id);
        Assert.Equal(scene.Clinician.UserId, oldest.AuthorUserId);
    }

    [Fact]
    public async Task Evolution_input_is_validated()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var other = await NewScopedSceneAsync();
        var token = scene.Clinician.Token;
        var url = Url(scene, "/evolutions");

        var empty = await PostJsonAsync(token, url, new { text = "  " });
        var tooLong = await PostJsonAsync(token, url, new { text = new string('x', 10_001) });
        var foreignAppointment = await PostJsonAsync(token, url, new { text = "ok", appointmentId = other.Appointment.Id });
        var randomAppointment = await PostJsonAsync(token, url, new { text = "ok", appointmentId = Guid.NewGuid() });
        var payload = await PostJsonAsync(token, url, new { text = "ok", specialtyPayload = new { tooth = 36 } });

        Assert.All([empty, tooLong, foreignAppointment, randomAppointment, payload], r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
    }

    [Fact]
    public async Task Cancelled_appointment_cannot_be_linked_to_an_evolution()
    {
        var (scene, appointment) = await NewScopedSceneAsync();
        (await PostAsync(scene.Secretary.Token, $"/api/scheduling/appointments/{appointment.Id}/cancel", new CancelRequest("clinic", "test"))).EnsureSuccessStatusCode();
        var second = await BookOkAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Tuesday), 9));

        var cancelled = await PostJsonAsync(scene.Clinician.Token, Url(scene, "/evolutions"), new { text = "x", appointmentId = appointment.Id });
        var live = await PostJsonAsync(scene.Clinician.Token, Url(scene, "/evolutions"), new { text = "x", appointmentId = second.Id });

        Assert.Equal(HttpStatusCode.BadRequest, cancelled.StatusCode);
        Assert.Equal(HttpStatusCode.Created, live.StatusCode);
    }

    [Fact]
    public async Task Addendum_of_another_clinician_is_forbidden_and_audited()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);
        var colleague = await ActorAsync(Clinical.Identity.Contracts.TeamRole.Clinician);

        var response = await PostJsonAsync(colleague.Token, Url(scene, $"/evolutions/{evolution.Id}/addenda"), new { reason = "r", text = "t" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(1L, await DeniedCountAsync(colleague.UserId));
        Assert.Equal(1L, await ClinicalEventsAsync(colleague.UserId, "denied", scene.PatientId));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM medical_records.addenda WHERE evolution_id = @e", ("e", evolution.Id)));
    }

    [Fact]
    public async Task Addendum_needs_reason_and_text_and_an_existing_evolution()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);
        var token = scene.Clinician.Token;

        var noReason = await PostJsonAsync(token, Url(scene, $"/evolutions/{evolution.Id}/addenda"), new { text = "t" });
        var noText = await PostJsonAsync(token, Url(scene, $"/evolutions/{evolution.Id}/addenda"), new { reason = "r" });
        var missing = await PostJsonAsync(token, Url(scene, $"/evolutions/{Guid.NewGuid()}/addenda"), new { reason = "r", text = "t" });

        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noText.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Template_endpoint_returns_the_provisional_dentistry_form_without_ui_text()
    {
        var (scene, _) = await NewScopedSceneAsync();

        var template = await ReadAsync<AnamnesisTemplateResponse>(await GetAsync(scene.Clinician.Token, "/api/medical-records/templates/anamnesis"));

        Assert.Equal(("dentistry", true), (template.Specialty, template.IsProvisional));
        Assert.Contains(template.Fields, f => f is { Key: "chief-complaint", Required: true });
        Assert.Contains(template.Fields, f => f is { Key: "allergies", IsAlert: true });
    }

    [Fact]
    public async Task Unknown_patient_answers_404_on_every_route()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var token = scene.Clinician.Token;
        var ghost = $"/api/medical-records/{Guid.NewGuid()}";

        var responses = new[]
        {
            await GetAsync(token, ghost),
            await GetAsync(token, ghost + "/anamnesis/versions"),
            await PostJsonAsync(token, ghost + "/anamnesis", new { answers = ValidAnswers }),
            await PostJsonAsync(token, ghost + "/evolutions", new { text = "x" }),
            await PostJsonAsync(token, $"{ghost}/evolutions/{Guid.NewGuid()}/addenda", new { reason = "r", text = "t" }),
        };

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    [Fact]
    public async Task Every_in_scope_read_and_write_is_audited_with_the_opaque_patient_id()
    {
        var (scene, _) = await NewScopedSceneAsync();
        var token = scene.Clinician.Token;
        var user = scene.Clinician.UserId;

        await AnamnesisOkAsync(token, scene);
        var evolution = await EvolutionOkAsync(token, scene);
        (await PostJsonAsync(token, Url(scene, $"/evolutions/{evolution.Id}/addenda"), new { reason = "r", text = "t" })).EnsureSuccessStatusCode();
        (await GetAsync(token, Url(scene))).EnsureSuccessStatusCode();
        (await GetAsync(token, Url(scene, "/anamnesis/versions"))).EnsureSuccessStatusCode();
        (await GetAsync(token, "/api/medical-records/templates/anamnesis")).EnsureSuccessStatusCode();

        Assert.Equal(3L, await ClinicalEventsAsync(user, "create", scene.PatientId));
        Assert.Equal(2L, await ClinicalEventsAsync(user, "read", scene.PatientId));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM audit.clinical_access_events WHERE user_id = @u AND patient_id IS NULL AND action = 'read'", ("u", user)));
        Assert.Equal(0L, await ClinicalEventsAsync(user, "denied"));
    }

    [Fact]
    public async Task Audit_events_hold_no_clinical_content()
    {
        var (scene, _) = await NewScopedSceneAsync();
        await AnamnesisOkAsync(scene.Clinician.Token, scene);
        (await GetAsync(scene.Clinician.Token, Url(scene))).EnsureSuccessStatusCode();

        var dump = await ScalarAsync<string>("SELECT string_agg(t::text, ' ') FROM audit.clinical_access_events t WHERE user_id = @u", ("u", scene.Clinician.UserId));

        Assert.DoesNotContain("Penicillin", dump, StringComparison.Ordinal);
        Assert.DoesNotContain("Maria", dump, StringComparison.Ordinal);
    }
}
