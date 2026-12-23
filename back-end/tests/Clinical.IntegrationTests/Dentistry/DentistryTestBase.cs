using System.Net;
using Clinical.Dentistry;
using Clinical.IntegrationTests.MedicalRecords;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Dentistry;

public abstract class DentistryTestBase(ApiFixture api) : MedicalRecordsTestBase(api)
{
    protected static string OdontogramUrl(Scene scene, string suffix = "") => $"/api/dentistry/patients/{scene.PatientId}/odontogram{suffix}";

    protected static object Condition(int tooth, string code, params string[] faces) => new { tooth, faces, kind = "condition", code };

    protected static object Batch(Guid evolutionId, params object[] items) => new { evolutionId, items };

    protected Task<ProcedureResponse> CreateProcedureOkAsync(Actor admin, string? code = null, decimal price = 150m)
    {
        var body = new { code = code ?? $"P-{Guid.NewGuid():N}"[..12], name = "Composite restoration", defaultPrice = price };
        return Client.SendAsync(HttpMethod.Post, "/api/dentistry/procedures", admin.Token, body)
            .ContinueWith(task => ReadAsync<ProcedureResponse>(task.Result, HttpStatusCode.Created)).Unwrap();
    }

    /// <summary>Posts a batch as the scene clinician after writing a fresh evolution.</summary>
    protected async Task<IReadOnlyList<EntryResponse>> RecordOkAsync(Scene scene, params object[] items)
    {
        var evolution = await EvolutionOkAsync(scene.Clinician.Token, scene);
        var response = await PostJsonAsync(scene.Clinician.Token, OdontogramUrl(scene, "/entries"), Batch(evolution.Id, items));
        return await ReadAsync<IReadOnlyList<EntryResponse>>(response, HttpStatusCode.Created);
    }

    protected static string PlansUrl(Scene scene, string suffix = "") => $"/api/dentistry/patients/{scene.PatientId}/treatment-plans{suffix}";

    protected Task<PlanResponse> CreatePlanOkAsync(string token, Scene scene, Guid? basedOn = null) =>
        PostJsonAsync(token, PlansUrl(scene), new { basedOn })
            .ContinueWith(task => ReadAsync<PlanResponse>(task.Result, HttpStatusCode.Created)).Unwrap();

    protected Task<HttpResponseMessage> PutItemsAsync(string token, Scene scene, Guid planId, int? revision, params object[] items) =>
        SendWithIfMatchAsync(token, PlansUrl(scene, $"/{planId}/items"), revision, new { items });

    private async Task<HttpResponseMessage> SendWithIfMatchAsync(string token, string url, int? revision, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, url) { Content = System.Net.Http.Json.JsonContent.Create(body) };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        if (revision is { } value)
        {
            request.Headers.TryAddWithoutValidation("If-Match", $"\"{value}\"");
        }

        return await Client.SendAsync(request, Ct);
    }

    protected static object PlanItem(Guid procedureId, int? tooth, int stage, string[]? faces = null, int quantity = 1, decimal? unitPrice = null) =>
        new { procedureId, tooth, faces, quantity, unitPrice, stage };

    protected async Task<PlanResponse> ActivatedPlanAsync(Scene scene, Guid procedureId, int? tooth = 36)
    {
        var draft = await CreatePlanOkAsync(scene.Clinician.Token, scene);
        var filled = await ReadAsync<PlanResponse>(await PutItemsAsync(scene.Clinician.Token, scene, draft.Plan.Id, draft.Plan.Revision, PlanItem(procedureId, tooth, 1, ["O"])));
        return await ReadAsync<PlanResponse>(await PostJsonAsync(scene.Clinician.Token, PlansUrl(scene, $"/{filled.Plan.Id}/activate"), new { }));
    }

    protected Task<OdontogramResponse> OdontogramOkAsync(string token, Scene scene, string query = "") =>
        GetAsync(token, OdontogramUrl(scene) + query).ContinueWith(task => ReadAsync<OdontogramResponse>(task.Result)).Unwrap();
}
