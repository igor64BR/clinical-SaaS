using Clinical.DevSeed;
using Npgsql;

namespace Clinical.IntegrationTests.Support;

public sealed record SeedSnapshot(IReadOnlyList<Guid> Tenants, IReadOnlyList<UnitRow> Units);

public sealed record UnitRow(Guid Id, Guid TenantId, string Name);

/// <summary>Migrated database (via EF) where the seed command runs as <c>clinical_migrator</c>.</summary>
public sealed class SeedDatabaseFixture : IAsyncLifetime
{
    private readonly TenantDatabaseFixture _database = TenantDatabaseFixture.Empty();

    public static async Task<SeedDatabaseFixture> CreateEmptyAsync()
    {
        var fixture = new SeedDatabaseFixture();
        await fixture.InitializeAsync();
        return fixture;
    }

    public async ValueTask InitializeAsync() => await _database.InitializeAsync();

    public async Task<int> RunSeedAsync(string environment) =>
        await SeedApp.RunAsync(
            ["--environment", environment],
            new Dictionary<string, string?> { ["ConnectionStrings:Migrator"] = _database.MigratorConnectionString });

    public async Task<SeedSnapshot> SnapshotAsync()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(_database.SuperuserConnectionString);
        var tenants = new List<Guid>();
        await using (var command = new NpgsqlCommand("SELECT id FROM organizations.tenants ORDER BY id", connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                tenants.Add(reader.GetGuid(0));
            }
        }

        var units = new List<UnitRow>();
        await using (var command = new NpgsqlCommand("SELECT id, tenant_id, name FROM organizations.units ORDER BY id", connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                units.Add(new UnitRow(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2)));
            }
        }

        return new SeedSnapshot(tenants, units);
    }

    public async Task<List<T>> QueryAsync<T>(string sql)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(_database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<T>();
        while (await reader.ReadAsync())
        {
            values.Add(reader.GetFieldValue<T>(0));
        }

        return values;
    }

    public async ValueTask DisposeAsync() => await _database.DisposeAsync();
}
