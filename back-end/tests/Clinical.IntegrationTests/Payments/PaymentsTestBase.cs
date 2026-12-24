using System.Net;
using Clinical.Catalog.Services;
using Clinical.IntegrationTests.Scheduling;
using Clinical.IntegrationTests.Support;
using Clinical.Payments;
using Clinical.Scheduling.Appointments;

namespace Clinical.IntegrationTests.Payments;

public abstract class PaymentsTestBase(ApiFixture api) : SchedulingTestBase(api)
{
    /// <summary>The scene service costs R$ 100,00 (10,000 cents).</summary>
    protected const long ServiceCents = 10_000;

    protected async Task<(Scene Scene, AppointmentResponse Appointment)> NewBookedSceneAsync(Guid? tenant = null)
    {
        var scene = await NewSceneAsync(tenant);
        return (scene, await BookOkAsync(scene.Secretary.Token, scene, At(Next(DayOfWeek.Monday), 9)));
    }

    protected static string ChargeUrl(Guid appointment) => $"/api/payments/appointments/{appointment}";

    protected static string PayUrl(Guid appointment) => $"/api/payments/appointments/{appointment}/payments";

    protected static string RefundUrl(Guid payment) => $"/api/payments/payments/{payment}/refunds";

    protected Task<HttpResponseMessage> GetAsync(string token, string url) => Client.SendAsync(HttpMethod.Get, url, token);

    protected Task<HttpResponseMessage> PayAsync(string token, Guid appointment, long cents, string method = "cash", string? note = null, string? reference = null) =>
        PostAsync(token, PayUrl(appointment), new RegisterPaymentRequest(method, cents, note, reference));

    protected async Task<ChargeResponse> PayOkAsync(string token, Guid appointment, long cents, string method = "cash") =>
        await ReadAsync<ChargeResponse>(await PayAsync(token, appointment, cents, method), HttpStatusCode.Created);

    protected Task<HttpResponseMessage> RefundAsync(string token, Guid payment, long cents, string? reason = "Customer request") =>
        PostAsync(token, RefundUrl(payment), new RefundRequest(cents, reason!));

    protected async Task<ChargeResponse> ChargeOkAsync(string token, Guid appointment) =>
        await ReadAsync<ChargeResponse>(await GetAsync(token, ChargeUrl(appointment)));

    protected Task<HttpResponseMessage> LedgerAsync(string token, Guid unit, DateTimeOffset from, DateTimeOffset to, string extra = "") =>
        GetAsync(token, $"/api/payments/ledger?unitId={unit}&from={Iso(from)}&to={Iso(to)}{extra}");

    protected static (DateTimeOffset From, DateTimeOffset To) AroundNow() => (DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1));
}
