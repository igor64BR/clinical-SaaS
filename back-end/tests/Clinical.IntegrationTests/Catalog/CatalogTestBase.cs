using System.Net;
using System.Net.Http.Json;
using Clinical.Catalog.Services;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Catalog;

public abstract class CatalogTestBase(ApiFixture api) : ApiTestBase(api)
{
    protected static string UniqueName(string prefix = "Service") => $"{prefix} {Guid.NewGuid():N}";

    protected static ServiceRequest NewRequest(string? name = null, int minutes = 30, decimal price = 150m) => new(name ?? UniqueName(), minutes, price);

    protected Guid UnitOf(Guid tenant) => tenant == TenantA ? Database.UnitsOfA[0] : Database.UnitsOfB[0];

    protected async Task<string> TokenAsync(TeamRole role, Guid? tenant = null)
    {
        var tenantId = tenant ?? TenantA;
        var (_, email) = await NewUserAsync(false, (tenantId, UnitOf(tenantId), role));
        return (await Client.LoginOkAsync(email)).AccessToken;
    }

    protected async Task<ServiceResponse> CreateOkAsync(string adminToken, ServiceRequest? request = null)
    {
        var response = await Client.SendAsync(HttpMethod.Post, "/api/catalog/services", adminToken, request ?? NewRequest());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ServiceResponse>(Ct))!;
    }

    protected async Task<List<ServiceResponse>> ListAsync(string token, string query = "")
    {
        var response = await Client.SendAsync(HttpMethod.Get, $"/api/catalog/services{query}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<ServiceResponse>>(Ct))!;
    }
}
