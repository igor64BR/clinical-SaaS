using System.Net.Http.Json;
using Clinical.Catalog.Contracts;
using Clinical.Catalog.Services;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.IntegrationTests.Catalog;

[Collection(ApiTestGroup.Name)]
public sealed class CatalogDirectoryTests(ApiFixture api) : CatalogTestBase(api)
{
    private async Task<T> WithDirectoryAsync<T>(Func<ICatalogDirectory, Task<T>> action)
    {
        await using var scope = Api.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<ICatalogDirectory>());
    }

    private async Task<(ServiceResponse Service, Guid Clinician)> ArrangeAsync()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var service = await CreateOkAsync(admin, NewRequest(minutes: 45, price: 200m));
        var clinician = Guid.NewGuid();
        var response = await Client.SendAsync(HttpMethod.Put, $"/api/catalog/services/{service.Id}/clinicians", admin, new ClinicianSetRequest(UnitOf(TenantA), [clinician]));
        response.EnsureSuccessStatusCode();
        return (service, clinician);
    }

    [Fact]
    public async Task Returns_duration_and_price_of_an_active_service()
    {
        var (service, _) = await ArrangeAsync();

        var found = await WithDirectoryAsync(d => d.FindActiveServiceAsync(TenantA, service.Id, Ct));

        Assert.NotNull(found);
        Assert.Equal((45, 200m), (found.DurationMinutes, found.Price));
    }

    [Fact]
    public async Task Other_tenant_sees_nothing()
    {
        var (service, clinician) = await ArrangeAsync();

        Assert.Null(await WithDirectoryAsync(d => d.FindActiveServiceAsync(TenantB, service.Id, Ct)));
        Assert.False(await WithDirectoryAsync(d => d.IsClinicianEnabledAsync(TenantB, service.Id, UnitOf(TenantA), clinician, Ct)));
        Assert.Empty(await WithDirectoryAsync(d => d.GetEnabledClinicianIdsAsync(TenantB, service.Id, UnitOf(TenantA), Ct)));
    }

    [Fact]
    public async Task Clinician_is_enabled_only_in_its_unit()
    {
        var (service, clinician) = await ArrangeAsync();

        Assert.True(await WithDirectoryAsync(d => d.IsClinicianEnabledAsync(TenantA, service.Id, UnitOf(TenantA), clinician, Ct)));
        Assert.False(await WithDirectoryAsync(d => d.IsClinicianEnabledAsync(TenantA, service.Id, Database.UnitsOfA[1], clinician, Ct)));
        Assert.False(await WithDirectoryAsync(d => d.IsClinicianEnabledAsync(TenantA, service.Id, UnitOf(TenantA), Guid.NewGuid(), Ct)));
        Assert.Equal([clinician], await WithDirectoryAsync(d => d.GetEnabledClinicianIdsAsync(TenantA, service.Id, UnitOf(TenantA), Ct)));
    }

    [Fact]
    public async Task Inactive_service_is_absent_and_has_no_enabled_clinicians()
    {
        var (service, clinician) = await ArrangeAsync();
        var admin = await TokenAsync(TeamRole.Admin);
        (await Client.SendAsync(HttpMethod.Post, $"/api/catalog/services/{service.Id}/deactivate", admin)).EnsureSuccessStatusCode();

        Assert.Null(await WithDirectoryAsync(d => d.FindActiveServiceAsync(TenantA, service.Id, Ct)));
        Assert.False(await WithDirectoryAsync(d => d.IsClinicianEnabledAsync(TenantA, service.Id, UnitOf(TenantA), clinician, Ct)));
        Assert.Empty(await WithDirectoryAsync(d => d.GetEnabledClinicianIdsAsync(TenantA, service.Id, UnitOf(TenantA), Ct)));
    }
}
