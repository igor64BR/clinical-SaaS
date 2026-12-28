using Clinical.DevSeed;
using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Seed;

public sealed class DevSeedTests(SeedDatabaseFixture database) : IClassFixture<SeedDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly Guid[] CoreTenants = [OrganizationsSeeder.TenantId(1), OrganizationsSeeder.TenantId(2)];

    [Fact]
    public async Task Seed_is_idempotent_and_keeps_the_same_ids()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var first = await database.SnapshotAsync();

        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var second = await database.SnapshotAsync();

        // 2 core organizations (2 units each) plus the 6 realistic ones of the platform seed.
        Assert.Equal(8, first.Tenants.Count);
        Assert.Equal(4, first.Units.Count(unit => CoreTenants.Contains(unit.TenantId)));
        Assert.Equal(14, first.Units.Count);
        Assert.Equal(first.Tenants, second.Tenants);
        Assert.Equal(first.Units, second.Units);
    }

    [Fact]
    public async Task Seed_gives_each_tenant_two_units()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var snapshot = await database.SnapshotAsync();

        Assert.All(CoreTenants, tenantId => Assert.Equal(2, snapshot.Units.Count(unit => unit.TenantId == tenantId)));
    }

    [Fact]
    public async Task Seed_creates_patients_in_both_orgs_with_a_minor_and_a_guardian_and_is_idempotent()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var first = await database.QueryAsync<string>(
            "SELECT p.tenant_id || ':' || p.id || ':' || g.status FROM patients.patients p JOIN patients.guardianships g ON g.patient_id = p.id ORDER BY 1");
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var second = await database.QueryAsync<string>(
            "SELECT p.tenant_id || ':' || p.id || ':' || g.status FROM patients.patients p JOIN patients.guardianships g ON g.patient_id = p.id ORDER BY 1");
        var tenants = await database.QueryAsync<long>("SELECT count(DISTINCT tenant_id) FROM patients.patients");
        var total = await database.QueryAsync<long>("SELECT count(*) FROM patients.patients");

        Assert.Equal(2, first.Count);
        Assert.Equal(first, second);
        Assert.Equal(2L, tenants.Single());
        Assert.Equal(10L, total.Single());
    }

    [Fact]
    public async Task Seed_gives_the_patient_account_three_notifications_two_unread_and_is_idempotent()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var total = await database.QueryAsync<long>("SELECT count(*) FROM notifications.user_notifications");
        var unread = await database.QueryAsync<long>("SELECT count(*) FROM notifications.user_notifications WHERE read_at IS NULL");

        Assert.Equal(3L, total.Single());
        Assert.Equal(2L, unread.Single());
    }

    [Fact]
    public async Task Seed_gives_the_organization_1_clinician_working_hours_and_is_idempotent()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var rows = await database.QueryAsync<long>("SELECT count(*) FROM scheduling.working_hours");

        // 10 from SchedulingSeeder (unit 1) + 5 from IndicatorsDemoSeeder (unit 2).
        Assert.Equal(15L, rows.Single());
    }

    [Fact]
    public async Task Seed_gives_the_seeded_patient_a_record_with_anamnesis_and_two_evolutions_and_is_idempotent()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var records = await database.QueryAsync<long>("SELECT count(*) FROM medical_records.medical_records");
        var anamnesis = await database.QueryAsync<long>("SELECT count(*) FROM medical_records.anamnesis_versions");
        var evolutions = await database.QueryAsync<long>("SELECT count(*) FROM medical_records.evolutions");
        var scope = await database.QueryAsync<long>($"SELECT count(*) FROM scheduling.appointments WHERE id = '{SchedulingSeeder.AppointmentId}' AND status = 'Completed'");

        Assert.Equal((1L, 1L, 2L, 1L), (records.Single(), anamnesis.Single(), evolutions.Single(), scope.Single()));
    }

    [Fact]
    public async Task Seed_gives_every_unit_the_default_catalog_and_the_seeded_patient_an_odontogram_and_a_plan_and_is_idempotent()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var procedures = await database.QueryAsync<long>("SELECT count(*) FROM dentistry.procedures");
        var entries = await database.QueryAsync<long>("SELECT count(*) FROM dentistry.odontogram_entries");
        var linked = await database.QueryAsync<long>("SELECT count(*) FROM dentistry.odontogram_entries d JOIN medical_records.evolutions e ON e.id = d.evolution_id AND e.author_user_id = d.author_id");

        var plans = await database.QueryAsync<string>("SELECT status || ':' || (SELECT count(*) FROM dentistry.treatment_plan_items) FROM dentistry.treatment_plans");

        Assert.Equal((4L * Clinical.Dentistry.Procedures.DefaultProcedureCatalog.Items.Count, 2L, 2L), (procedures.Single(), entries.Single(), linked.Single()));
        Assert.Equal("active:2", plans.Single());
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
