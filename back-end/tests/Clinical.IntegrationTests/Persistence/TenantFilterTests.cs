using Clinical.IntegrationTests.Support;
using Clinical.Organizations;
using Microsoft.EntityFrameworkCore;

namespace Clinical.IntegrationTests.Persistence;

public sealed class TenantFilterTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ef_query_returns_only_units_of_the_current_tenant()
    {
        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenantId =>
            {
                await using var context = database.CreateAppContext(tenantId);
                return await context.Units.Select(unit => unit.Id).ToListAsync(Ct);
            },
            TenantDatabaseFixture.TenantA,
            database.UnitsOfA,
            TenantDatabaseFixture.TenantB,
            database.UnitsOfB);
    }

    [Fact]
    public async Task Ef_query_without_tenant_returns_nothing()
    {
        await using var context = database.CreateAppContext(tenantId: null);

        Assert.Empty(await context.Units.ToListAsync(Ct));
    }

    [Fact]
    public async Task Ef_filter_is_not_the_only_barrier_database_rejects_ignored_filters()
    {
        await using var context = database.CreateAppContext(TenantDatabaseFixture.TenantA);

        var visible = await context.Units.IgnoreQueryFilters().Select(unit => unit.Id).ToListAsync(Ct);

        Assert.Equal(database.UnitsOfA.Order(), visible.Order());
    }

    [Fact]
    public async Task Ef_write_for_another_tenant_is_rejected()
    {
        await TenantIsolationAssertions.AssertWriteRejectedAsync(async () =>
        {
            await using var context = database.CreateAppContext(TenantDatabaseFixture.TenantA);
            context.Units.Add(new Unit
            {
                Id = Guid.NewGuid(),
                TenantId = TenantDatabaseFixture.TenantB,
                Name = "intruder",
                CreatedAt = DateTimeOffset.UtcNow,
            });
            await context.SaveChangesAsync(Ct);
        });
    }

    [Fact]
    public async Task Pooled_physical_connection_serves_tenant_b_without_leaking_tenant_a()
    {
        // The app connection string allows a single pooled connection, so both contexts share it.
        await using (var contextA = database.CreateAppContext(TenantDatabaseFixture.TenantA))
        {
            Assert.Equal(database.UnitsOfA.Count, await contextA.Units.CountAsync(Ct));
        }

        await using var contextB = database.CreateAppContext(TenantDatabaseFixture.TenantB);
        var seenByB = await contextB.Units.IgnoreQueryFilters().Select(unit => unit.Id).ToListAsync(Ct);

        Assert.Equal(database.UnitsOfB.Order(), seenByB.Order());
    }

    [Fact]
    public async Task Migrations_create_module_schema_with_own_history_table()
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.SuperuserConnectionString);
        await using var command = new Npgsql.NpgsqlCommand(
            "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'organizations' AND table_name IN ('tenants', 'units', '__ef_migrations_history')",
            connection);

        Assert.Equal(3L, await command.ExecuteScalarAsync(Ct));
    }
}
