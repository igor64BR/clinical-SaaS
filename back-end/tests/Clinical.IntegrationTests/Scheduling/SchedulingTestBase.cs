using System.Net;
using System.Net.Http.Json;
using Clinical.Catalog.Services;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Patients;
using Clinical.IntegrationTests.Support;
using Clinical.Scheduling.Appointments;
using Clinical.Scheduling.Availability;
using Clinical.Scheduling.Hours;

namespace Clinical.IntegrationTests.Scheduling;

public sealed record Actor(Guid UserId, string Token);

/// <summary>One unit of one tenant with an admin, a secretary, a fresh clinician (own agenda), a service they perform and a patient.</summary>
public sealed record Scene(Guid Tenant, Guid Unit, Actor Admin, Actor Secretary, Actor Clinician, Guid ServiceId, Guid PatientId);

public abstract class SchedulingTestBase(ApiFixture api) : PatientsTestBase(api)
{
    protected static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    protected Guid UnitOf(Guid tenant) => tenant == TenantA ? Database.UnitsOfA[0] : Database.UnitsOfB[0];

    /// <summary>A local date at least two weeks ahead that falls on the given weekday.</summary>
    protected static DateOnly Next(DayOfWeek day)
    {
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Zone).DateTime).AddDays(14);
        while (date.DayOfWeek != day)
        {
            date = date.AddDays(1);
        }

        return date;
    }

    private static int _farCounter;

    /// <summary>
    /// A weekday date no other test uses. Units are shared by every test of a tenant, so a unit-wide day off
    /// would leak into unrelated bookings if two tests picked the same date.
    /// </summary>
    protected static DateOnly UniqueFar(DayOfWeek day) => Next(day).AddDays(7 * (8 + Interlocked.Increment(ref _farCounter)));

    protected static DateTimeOffset At(DateOnly date, int hour, int minute = 0)
    {
        var local = date.ToDateTime(new TimeOnly(hour, minute), DateTimeKind.Unspecified);
        return new DateTimeOffset(local, Zone.GetUtcOffset(local)).ToUniversalTime();
    }

    protected static string Iso(DateTimeOffset value) => Uri.EscapeDataString(value.ToString("O", System.Globalization.CultureInfo.InvariantCulture));

    protected static string Day(DateOnly date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    protected static readonly WorkingRange[] OfficeWeek =
    [
        .. Enumerable.Range(1, 5).SelectMany(day => new[] { new WorkingRange(day, "08:00", "12:00"), new WorkingRange(day, "14:00", "18:00") }),
    ];

    protected async Task<Actor> ActorAsync(TeamRole role, Guid? tenant = null)
    {
        var tenantId = tenant ?? TenantA;
        var (id, email) = await NewUserAsync(false, (tenantId, UnitOf(tenantId), role));
        return new Actor(id, (await Client.LoginOkAsync(email)).AccessToken);
    }

    protected async Task<Scene> NewSceneAsync(Guid? tenant = null, int minutes = 30, bool withHours = true)
    {
        var tenantId = tenant ?? TenantA;
        var unit = UnitOf(tenantId);
        var admin = await ActorAsync(TeamRole.Admin, tenantId);
        var secretary = await ActorAsync(TeamRole.Secretary, tenantId);
        var clinician = await ActorAsync(TeamRole.Clinician, tenantId);

        var created = await Client.SendAsync(HttpMethod.Post, "/api/catalog/services", admin.Token, new ServiceRequest($"Svc {Guid.NewGuid():N}", minutes, 100m));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var service = (await created.Content.ReadFromJsonAsync<ServiceResponse>(Ct))!;
        (await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{service.Id}/clinicians", admin.Token, new ClinicianSetRequest(unit, [clinician.UserId]))).EnsureSuccessStatusCode();

        var patient = await CreateOkAsync(secretary.Token, AdultRequest());
        var scene = new Scene(tenantId, unit, admin, secretary, clinician, service.Id, patient.Id);
        if (withHours)
        {
            (await PutHoursAsync(admin.Token, scene, OfficeWeek)).EnsureSuccessStatusCode();
        }

        return scene;
    }

    protected Task<HttpResponseMessage> PutHoursAsync(string token, Scene scene, IReadOnlyList<WorkingRange> ranges, Guid? clinician = null) =>
        Client.SendAsync(HttpMethod.Put, "/api/scheduling/working-hours", token, new WorkingHoursRequest(scene.Unit, clinician ?? scene.Clinician.UserId, ranges));

    protected Task<HttpResponseMessage> BookAsync(string token, Scene scene, DateTimeOffset startsAt, Guid? clinician = null, bool? confirmed = null) =>
        Client.SendAsync(HttpMethod.Post, "/api/scheduling/appointments", token, new CreateAppointmentRequest(scene.Unit, clinician ?? scene.Clinician.UserId, scene.PatientId, scene.ServiceId, startsAt, confirmed));

    protected async Task<AppointmentResponse> BookOkAsync(string token, Scene scene, DateTimeOffset startsAt, bool? confirmed = null)
    {
        var response = await BookAsync(token, scene, startsAt, confirmed: confirmed);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AppointmentResponse>(Ct))!;
    }

    protected Task<HttpResponseMessage> PostAsync(string token, string url, object? body = null) => Client.SendAsync(HttpMethod.Post, url, token, body);

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(Ct))!;
    }

    protected static async Task<string> CodeOfAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(Ct);
        return body.TryGetProperty("code", out var code) ? code.GetString()! : string.Empty;
    }

    protected Task<HttpResponseMessage> AvailabilityAsync(string token, Scene scene, DateOnly from, DateOnly to, Guid? clinician = null, Guid? service = null) =>
        Client.SendAsync(HttpMethod.Get, $"/api/scheduling/availability?unitId={scene.Unit}&clinicianId={clinician ?? scene.Clinician.UserId}&serviceId={service ?? scene.ServiceId}&from={Day(from)}&to={Day(to)}", token);

    protected async Task<List<DateTimeOffset>> SlotStartsAsync(string token, Scene scene, DateOnly from, DateOnly to)
    {
        var result = await ReadAsync<AvailabilityResponse>(await AvailabilityAsync(token, scene, from, to));
        return result.Slots.Select(slot => slot.StartsAt).ToList();
    }
}
