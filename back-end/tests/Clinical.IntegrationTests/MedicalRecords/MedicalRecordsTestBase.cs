using System.Net;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.MedicalRecords;
using Clinical.Scheduling.Appointments;

namespace Clinical.IntegrationTests.MedicalRecords;

public abstract class MedicalRecordsTestBase(ApiFixture api) : SchedulingTestBase(api)
{
    protected static readonly object ValidAnswers = new Dictionary<string, object>
    {
        ["chief-complaint"] = "Toothache",
        ["allergies"] = "Penicillin",
        ["uses-anticoagulant"] = false,
        ["systemic-conditions"] = new[] { "diabetes" },
    };

    /// <summary>A scene whose patient has a live appointment with the scene clinician in the active unit: the clinician is in scope.</summary>
    protected async Task<(Scene Scene, AppointmentResponse Appointment)> NewScopedSceneAsync(Guid? tenant = null)
    {
        var scene = await NewSceneAsync(tenant);
        var appointment = await BookOkAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Monday), 9));
        return (scene, appointment);
    }

    protected static string Url(Scene scene, string suffix = "") => $"/api/medical-records/{scene.PatientId}{suffix}";

    protected Task<HttpResponseMessage> GetAsync(string token, string url) => Client.SendAsync(HttpMethod.Get, url, token);

    protected Task<HttpResponseMessage> PostJsonAsync(string token, string url, object body) => Client.SendAsync(HttpMethod.Post, url, token, body);

    protected Task<AnamnesisVersionResponse> AnamnesisOkAsync(string token, Scene scene, object? answers = null, string? note = null) =>
        PostJsonAsync(token, Url(scene, "/anamnesis"), new { answers = answers ?? ValidAnswers, alertNote = note })
            .ContinueWith(task => ReadAsync<AnamnesisVersionResponse>(task.Result, HttpStatusCode.Created)).Unwrap();

    protected Task<EvolutionResponse> EvolutionOkAsync(string token, Scene scene, string text = "Patient evaluated.", Guid? appointmentId = null) =>
        PostJsonAsync(token, Url(scene, "/evolutions"), new { text, appointmentId })
            .ContinueWith(task => ReadAsync<EvolutionResponse>(task.Result, HttpStatusCode.Created)).Unwrap();

    protected Task<long> DeniedCountAsync(Guid user) =>
        ScalarAsync<long>("SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u", ("u", user));

    protected Task<long> ClinicalEventsAsync(Guid user, string action, Guid? patient = null) =>
        ScalarAsync<long>(
            "SELECT count(*) FROM audit.clinical_access_events WHERE user_id = @u AND action = @a AND (@p::uuid IS NULL OR patient_id = @p::uuid)",
            ("u", user),
            ("a", action),
            ("p", (object?)patient ?? DBNull.Value));
}
