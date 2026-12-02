using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Clinical.IntegrationTests.Support;

public abstract class ApiTestBase(ApiFixture api)
{
    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected ApiFixture Api { get; } = api;

    protected HttpClient Client { get; } = api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    protected TenantDatabaseFixture Database => Api.Database;

    protected static Guid TenantA => TenantDatabaseFixture.TenantA;

    protected static Guid TenantB => TenantDatabaseFixture.TenantB;

    protected async Task<(Guid Id, string Email)> NewUserAsync(
        bool isPlatformAdmin = false,
        params (Guid Tenant, Guid Unit, TeamRole Role)[] memberships)
    {
        var id = Guid.NewGuid();
        var email = await IdentityTestData.InsertUserAsync(Database, id, isPlatformAdmin: isPlatformAdmin);
        foreach (var (tenant, unit, role) in memberships)
        {
            await IdentityTestData.InsertMembershipAsync(Database, tenant, unit, id, role);
        }

        return (id, email);
    }

    protected async Task<T> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return (T)(await command.ExecuteScalarAsync(Ct))!;
    }
}
