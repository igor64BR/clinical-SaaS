using Clinical.DevSeed;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Seed;

public sealed class PlatformSeedTests(SeedDatabaseFixture database) : IClassFixture<SeedDatabaseFixture>
{
    [Fact]
    public async Task Seed_adds_six_realistic_organizations_with_units_and_one_suspended_and_is_idempotent()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var first = await database.QueryAsync<string>(
            "SELECT id || '|' || name || '|' || status || '|' || coalesce(cnpj, '') FROM organizations.tenants WHERE slug NOT LIKE 'clinica-%' ORDER BY slug");
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var second = await database.QueryAsync<string>(
            "SELECT id || '|' || name || '|' || status || '|' || coalesce(cnpj, '') FROM organizations.tenants WHERE slug NOT LIKE 'clinica-%' ORDER BY slug");

        Assert.Equal(6, first.Count);
        Assert.Equal(first, second);
        Assert.Single(first, row => row.Contains("|suspended|", StringComparison.Ordinal));
        Assert.DoesNotContain(first, row => row.Contains("E2E", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Seed_gives_the_platform_organizations_a_team_that_the_platform_view_counts()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var users = await database.QueryAsync<long>("SELECT count(*) FROM identity.users WHERE email NOT LIKE '%@test.com'");
        var counted = await database.QueryAsync<long>("SELECT user_count::bigint FROM platform.organizations_v WHERE slug = 'sorriso-vivo'");

        Assert.Equal(12L, users.Single());
        Assert.Equal(3L, counted.Single());
    }
}
