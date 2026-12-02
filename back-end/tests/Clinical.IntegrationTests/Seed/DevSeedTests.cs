using Clinical.DevSeed;
using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Seed;

public sealed class DevSeedTests(SeedDatabaseFixture database) : IClassFixture<SeedDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Seed_is_idempotent_and_keeps_the_same_ids()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var first = await database.SnapshotAsync();

        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var second = await database.SnapshotAsync();

        Assert.Equal(2, first.Tenants.Count);
        Assert.Equal(4, first.Units.Count);
        Assert.Equal(first.Tenants, second.Tenants);
        Assert.Equal(first.Units, second.Units);
    }

    [Fact]
    public async Task Seed_gives_each_tenant_two_units()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var snapshot = await database.SnapshotAsync();

        Assert.All(snapshot.Tenants, tenantId => Assert.Equal(2, snapshot.Units.Count(unit => unit.TenantId == tenantId)));
    }

    [Fact]
    public async Task Seed_refuses_production_and_writes_nothing()
    {
        await using var fresh = await SeedDatabaseFixture.CreateEmptyAsync();

        var exitCode = await fresh.RunSeedAsync("Production");
        var snapshot = await fresh.SnapshotAsync();

        Assert.NotEqual(0, exitCode);
        Assert.Empty(snapshot.Tenants);
        Assert.Empty(snapshot.Units);
    }

    [Fact]
    public async Task Seed_refuses_environment_not_listed_as_safe()
    {
        await using var fresh = await SeedDatabaseFixture.CreateEmptyAsync();

        Assert.NotEqual(0, await fresh.RunSeedAsync("Staging"));
    }
}
