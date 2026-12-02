using Npgsql;

namespace Clinical.IntegrationTests.Persistence;

public sealed class AppDoesNotMigrateTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [Fact]
    public async Task Starting_the_app_does_not_create_module_schemas()
    {
        await factory.CreateClient().GetAsync("/health/ready", TestContext.Current.CancellationToken);

        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT count(*) FROM information_schema.schemata WHERE schema_name = 'organizations'", connection);

        Assert.Equal(0L, await command.ExecuteScalarAsync(TestContext.Current.CancellationToken));
    }
}
