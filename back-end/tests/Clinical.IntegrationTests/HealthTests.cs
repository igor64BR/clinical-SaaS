using System.Net;

namespace Clinical.IntegrationTests;

public sealed class HealthTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [Fact]
    public async Task Ready_returns_200_when_database_is_up()
    {
        var response = await factory.CreateClient().GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OpenApi_document_is_served_in_development()
    {
        var response = await factory.CreateClient().GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"openapi\"", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public void All_modules_are_registered()
    {
        var codes = factory.Services.GetServices<Clinical.SharedKernel.Modules.ModuleDescriptor>()
            .Select(module => module.Code)
            .ToHashSet();

        Assert.Equal(
            ["AGE", "AUD", "BUS", "CAT", "IAM", "IND", "NOT", "ODO", "ORG", "PAC", "PAG", "PLT", "PRO"],
            codes.Order());
        Assert.True(factory.Services.GetServices<Clinical.SharedKernel.Modules.ModuleDescriptor>().Single(m => m.Code == "ODO").IsSpecialty);
    }
}

public sealed class HealthWithoutDatabaseTests(UnreachablePostgresApiFactory factory) : IClassFixture<UnreachablePostgresApiFactory>
{
    [Fact]
    public async Task Ready_returns_503_and_live_returns_200_when_database_is_down()
    {
        var client = factory.CreateClient();

        var ready = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        var live = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }
}
