using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Seed;

public sealed class PrivacySeedTests(SeedDatabaseFixture database) : IClassFixture<SeedDatabaseFixture>
{
    [Fact]
    public async Task Seed_links_the_patient_account_with_consent_and_one_open_request_and_is_idempotent()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var linked = await database.QueryAsync<long>(
            "SELECT count(*) FROM patients.patients p JOIN identity.users u ON u.id = p.user_id WHERE u.email = 'paciente@test.com' AND p.email = u.email");
        var consents = await database.QueryAsync<long>("SELECT count(*) FROM patients.consents WHERE version = '1'");
        var open = await database.QueryAsync<long>("SELECT count(*) FROM patients.data_subject_requests WHERE status = 'open' AND type = 'correction'");

        Assert.Equal(1L, linked.Single());
        Assert.Equal(2L, consents.Single());
        Assert.Equal(1L, open.Single());
    }
}
