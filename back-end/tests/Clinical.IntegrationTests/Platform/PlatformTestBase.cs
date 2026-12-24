using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Clinical.Notifications.Delivery;
using Clinical.Organizations.Platform;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Clinical.IntegrationTests.Platform;

public abstract class PlatformTestBase(ApiFixture api) : ApiTestBase(api)
{
    protected async Task<string> SuperAdminTokenAsync()
    {
        var (_, email) = await NewUserAsync(isPlatformAdmin: true);
        return (await Client.LoginOkAsync(email)).AccessToken;
    }

    protected async Task<string> TeamTokenAsync(TeamRole role, Guid? tenant = null)
    {
        var tenantId = tenant ?? TenantA;
        var unit = tenantId == TenantA ? Database.UnitsOfA[0] : Database.UnitsOfB[0];
        var (_, email) = await NewUserAsync(false, (tenantId, unit, role));
        return (await Client.LoginOkAsync(email)).AccessToken;
    }

    protected async Task<string> PatientTokenAsync()
    {
        var (_, email) = await NewUserAsync();
        return (await Client.LoginOkAsync(email)).AccessToken;
    }

    protected static string NewCnpj()
    {
        var random = new Random();
        var digits = Enumerable.Range(0, 12).Select(_ => random.Next(0, 10)).ToList();
        if (digits.Distinct().Count() == 1)
        {
            digits[0] = (digits[0] + 1) % 10;
        }

        digits.Add(Check(digits, [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]));
        digits.Add(Check(digits, [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]));
        return string.Concat(digits);
    }

    private static int Check(List<int> digits, int[] weights)
    {
        var rest = digits.Select((digit, index) => digit * weights[index]).Sum() % 11;
        return rest < 2 ? 0 : 11 - rest;
    }

    protected static CreateOrganizationRequest NewOrganization(string? adminEmail = null, string? cnpj = null, string? slug = null) =>
        new("Clinica Teste LTDA", "Clinica Teste", cnpj ?? NewCnpj(), slug ?? $"org-{Guid.NewGuid():N}"[..20], adminEmail ?? $"admin-{Guid.NewGuid():N}@example.test");

    protected async Task<CreatedOrganizationResponse> CreateOrganizationAsync(string token, CreateOrganizationRequest? request = null)
    {
        var response = await Client.SendAsync(HttpMethod.Post, "/api/platform/organizations", token, request ?? NewOrganization());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreatedOrganizationResponse>(Ct))!;
    }

    /// <summary>Organization with one active unit and one admin who can log in.</summary>
    protected async Task<(Guid Tenant, Guid Unit, string AdminEmail)> NewOrganizationWithAdminAsync(string superToken)
    {
        var created = await CreateOrganizationAsync(superToken);
        var unit = await IdentityTestData.InsertUnitAsync(Database, created.Id, "Unidade Teste");
        var (_, email) = await NewUserAsync(false, (created.Id, unit, TeamRole.Admin));
        return (created.Id, unit, email);
    }

    protected Task<int> DispatchOutboxAsync() =>
        new OutboxDispatcher(
            Api.Services.GetRequiredService<IServiceScopeFactory>(),
            TimeProvider.System,
            Options.Create(new DispatcherOptions()),
            NullLogger<OutboxDispatcher>.Instance).RunOnceAsync(Ct);

    protected async Task<T> GetAsync<T>(string token, string url)
    {
        var response = await Client.SendAsync(HttpMethod.Get, url, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(Ct))!;
    }
}
