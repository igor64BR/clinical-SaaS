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

    protected Task<OdontogramResponse> OdontogramOkAsync(string token, Scene scene, string query = "") =>
        GetAsync(token, OdontogramUrl(scene) + query).ContinueWith(task => ReadAsync<OdontogramResponse>(task.Result)).Unwrap();
}
