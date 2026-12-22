using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Patients.Registry;

namespace Clinical.IntegrationTests.Patients;

public abstract class PatientsTestBase(ApiFixture api) : ApiTestBase(api)
{
    private static int _cpfSeed = 100_000_000;

    /// <summary>Valid CPF (correct check digits), unique per call.</summary>
    protected static string NewCpf()
    {
        var digits = Interlocked.Increment(ref _cpfSeed).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(9, '1').Select(c => c - '0').ToList();
        digits.Add(CheckDigit(digits));
        digits.Add(CheckDigit(digits));
        return string.Concat(digits);
    }

    private static int CheckDigit(List<int> digits)
    {
        var sum = digits.Select((d, i) => d * (digits.Count + 1 - i)).Sum();
        var rest = sum * 10 % 11;
        return rest == 10 ? 0 : rest;
    }

    protected static string NewMobile() => $"+55119{Random.Shared.Next(10_000_000, 99_999_999)}";

    protected static PatientRequest AdultRequest(string? name = null, string? cpf = null, string? mobile = null) =>
        new(name ?? "Maria Souza", null, cpf ?? NewCpf(), new DateOnly(1990, 5, 20), "maria@example.test", mobile ?? NewMobile(), null, null);

    protected static PatientRequest MinorRequest(Guid? guardian, string? name = null) =>
        new(name ?? "Pedro Souza", null, NewCpf(), DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8), null, NewMobile(), null, guardian);

    protected async Task<string> TokenAsync(TeamRole role, Guid? tenant = null)
    {
        var tenantId = tenant ?? TenantA;
        var unit = tenantId == TenantA ? Database.UnitsOfA[0] : Database.UnitsOfB[0];
        var (_, email) = await NewUserAsync(false, (tenantId, unit, role));
        return (await Client.LoginOkAsync(email)).AccessToken;
    }

    protected async Task<PatientResponse> CreateOkAsync(string token, PatientRequest request)
    {
        var response = await Client.SendAsync(HttpMethod.Post, "/api/patients", token, request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PatientResponse>(Ct))!;
    }

    protected async Task<PatientPage> SearchAsync(string token, string query)
    {
        var response = await Client.SendAsync(HttpMethod.Get, $"/api/patients?q={Uri.EscapeDataString(query)}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PatientPage>(Ct))!;
    }
}
