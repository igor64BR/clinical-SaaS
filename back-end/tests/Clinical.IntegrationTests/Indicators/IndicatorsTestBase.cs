using System.Net;
using System.Net.Http.Json;
using Clinical.Catalog.Services;
using Clinical.Identity.Contracts;
using Clinical.Indicators;
using Clinical.IntegrationTests.Payments;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling;
using Clinical.Scheduling.Appointments;

namespace Clinical.IntegrationTests.Indicators;

public abstract class IndicatorsTestBase(ApiFixture api) : PaymentsTestBase(api)
{
    protected const string Url = "/api/indicators";

    /// <summary>A Tuesday no other test uses. Metrics are read with a clinician or service filter, so other scenes of the unit never leak in.</summary>
    protected static DateOnly FarTuesday() => UniqueFar(DayOfWeek.Tuesday);

    protected static string Custom(DateOnly from, DateOnly to, string extra = "") => $"{Url}?period=custom&from={Day(from)}&to={Day(to)}{extra}";

    protected async Task<Guid> NewPatientAsync(Scene scene) => (await CreateOkAsync(scene.Secretary.Token, AdultRequest())).Id;

    /// <summary>Books a half hour appointment for the patient with the scene clinician (or another one).</summary>
    protected async Task<AppointmentResponse> BookForAsync(Scene scene, Guid patient, DateOnly date, int hour, int minute = 0, Guid? clinician = null)
    {
        var response = await BookAsync(scene.Secretary.Token, scene with { PatientId = patient }, At(date, hour, minute), clinician);
        return await ReadAsync<AppointmentResponse>(response, HttpStatusCode.Created);
    }

    /// <summary>Status changes in the past are not possible through the API, so the tests set the final status in the database.</summary>
    protected async Task SetStatusAsync(Guid appointment, AppointmentStatus status) =>
        Assert.Equal(1L, await ScalarAsync<long>(
            "WITH changed AS (UPDATE scheduling.appointments SET status = @s WHERE id = @i RETURNING 1) SELECT count(*) FROM changed",
            ("s", status.ToString()),
            ("i", appointment)));

    /// <summary>Books, optionally pays, then sets the final status.</summary>
    protected async Task<Guid> SeedAsync(Scene scene, DateOnly date, int hour, int minute, AppointmentStatus status, long paidCents = 0, Guid? clinician = null, Guid? patient = null)
    {
        var booked = await BookForAsync(scene, patient ?? await NewPatientAsync(scene), date, hour, minute, clinician);
        if (paidCents > 0)
        {
            await PayOkAsync(scene.Secretary.Token, booked.Id, paidCents);
        }

        if (status != AppointmentStatus.AwaitingConfirmation && status != AppointmentStatus.Confirmed)
        {
            await SetStatusAsync(booked.Id, status);
        }

        return booked.Id;
    }

    protected async Task<IndicatorsResponse> IndicatorsOkAsync(string token, string url) =>
        await ReadAsync<IndicatorsResponse>(await Client.SendAsync(HttpMethod.Get, url, token));

    protected async Task<Actor> SecondClinicianAsync(Scene scene, Guid tenant)
    {
        var second = await ActorAsync(TeamRole.Clinician, tenant);
        (await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{scene.ServiceId}/clinicians", scene.Admin.Token, new ClinicianSetRequest(scene.Unit, [scene.Clinician.UserId, second.UserId]))).EnsureSuccessStatusCode();
        (await PutHoursAsync(scene.Admin.Token, scene, OfficeWeek, second.UserId)).EnsureSuccessStatusCode();
        return second;
    }

    protected static async Task<IndicatorPreferencesResponse> ReadPreferencesAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<IndicatorPreferencesResponse>(Ct))!;
}
