using Clinical.Audit.Persistence;
using Clinical.Catalog.Persistence;
using Clinical.Dentistry.Persistence;
using Clinical.Identity.Persistence;
using Clinical.Indicators.Persistence;
using Clinical.MedicalRecords.Persistence;
using Clinical.Notifications.Persistence;
using Clinical.Organizations;
using Clinical.Organizations.Persistence;
using Clinical.Patients.Persistence;
using Clinical.Payments.Persistence;
using Clinical.Platform.Persistence;
using Clinical.Scheduling.Persistence;
using Clinical.SharedKernel.Persistence;
using DotNet.Testcontainers.Configurations;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Clinical.IntegrationTests.Support;

/// <summary>
/// Reusable isolation harness: Postgres with the real role init script, migrations applied by EF
/// (<c>Database.MigrateAsync()</c>) and two tenants (A and B) with two units each.
/// Future endpoint tests reuse it to prove tenant A never reads or writes tenant B data.
/// </summary>
public sealed class TenantDatabaseFixture : IAsyncLifetime
{
    private const string Database = "clinical";
    private const string MigratorPassword = "migrator-test";
    private const string AppPassword = "app-test";
    private const string PlatformPassword = "platform-test";

    private readonly bool _withSampleTenants;
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine")
        .WithDatabase(Database)
        .WithEnvironment("CLINICAL_MIGRATOR_PASSWORD", MigratorPassword)
        .WithEnvironment("CLINICAL_APP_PASSWORD", AppPassword)
        .WithEnvironment("CLINICAL_PLATFORM_PASSWORD", PlatformPassword)
        .WithBindMount(RepositoryPaths.RolesInitScript, "/docker-entrypoint-initdb.d/01-roles.sh", AccessMode.ReadOnly)
        .Build();

    public TenantDatabaseFixture()
        : this(withSampleTenants: true)
    {
    }

    private TenantDatabaseFixture(bool withSampleTenants) => _withSampleTenants = withSampleTenants;

    /// <summary>Migrated database without any tenant rows.</summary>
    public static TenantDatabaseFixture Empty() => new(withSampleTenants: false);

    public static Guid TenantA { get; } = Guid.Parse("a0000000-0000-0000-0000-00000000000a");

    public static Guid TenantB { get; } = Guid.Parse("b0000000-0000-0000-0000-00000000000b");

    public IReadOnlyList<Guid> UnitsOfA { get; } = [Guid.NewGuid(), Guid.NewGuid()];

    public IReadOnlyList<Guid> UnitsOfB { get; } = [Guid.NewGuid(), Guid.NewGuid()];

    public string MigratorConnectionString => Connection("clinical_migrator", MigratorPassword);

    /// <summary>Pool limited to one physical connection so pool reuse is deterministic.</summary>
    public string AppConnectionString => Connection("clinical_app", AppPassword) + ";Maximum Pool Size=1";

    /// <summary>App role without the single-connection pool limit, for the API under test.</summary>
    public string ApiConnectionString => Connection("clinical_app", AppPassword);

    public string PlatformConnectionString => Connection("clinical_platform", PlatformPassword);

    public string SuperuserConnectionString => _postgres.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        await using (var migrator = CreateContext(MigratorConnectionString, tenantId: null))
        {
            await migrator.Database.MigrateAsync();
            await MigrateModulesAsync();
            if (!_withSampleTenants)
            {
                return;
            }

            migrator.Tenants.AddRange(
                new Tenant { Id = TenantA, Name = "Tenant A", LegalName = "Tenant A LTDA", Slug = "tenant-a", CreatedAt = DateTimeOffset.UtcNow },
                new Tenant { Id = TenantB, Name = "Tenant B", LegalName = "Tenant B LTDA", Slug = "tenant-b", CreatedAt = DateTimeOffset.UtcNow });
            await migrator.SaveChangesAsync();
        }

        if (_withSampleTenants)
        {
            await SeedUnitsAsync(TenantA, UnitsOfA);
            await SeedUnitsAsync(TenantB, UnitsOfB);
        }
    }

    public async ValueTask DisposeAsync() => await _postgres.DisposeAsync();

    /// <summary>Context as <c>clinical_app</c> for the given tenant (null = no tenant).</summary>
    public OrganizationsDbContext CreateAppContext(Guid? tenantId) => CreateContext(AppConnectionString, tenantId);

    public static async Task<NpgsqlConnection> OpenAsync(string connectionString)
    {
        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        return connection;
    }

    public static OrganizationsDbContext CreateContext(string connectionString, Guid? tenantId)
    {
        var tenantContext = new TenantContext { TenantId = tenantId };
        var builder = new DbContextOptionsBuilder<OrganizationsDbContext>();
        builder.ConfigureModuleDb(connectionString, OrganizationsDbContext.SchemaName, new TenantConnectionInterceptor(tenantContext));
        return new OrganizationsDbContext(builder.Options, tenantContext);
    }

    /// <summary>Applies the Identity and Audit migrations with the same <c>MigrateAsync</c> path as Organizations.</summary>
    private async Task MigrateModulesAsync()
    {
        var tenantContext = new TenantContext();
        var identity = new DbContextOptionsBuilder<IdentityDbContext>();
        identity.ConfigureModuleDb(MigratorConnectionString, IdentityDbContext.SchemaName);
        await using (var context = new IdentityDbContext(identity.Options, tenantContext))
        {
            await context.Database.MigrateAsync();
        }

        var patients = new DbContextOptionsBuilder<PatientsDbContext>();
        patients.ConfigureModuleDb(MigratorConnectionString, PatientsDbContext.SchemaName);
        await using (var patientsContext = new PatientsDbContext(patients.Options, tenantContext))
        {
            await patientsContext.Database.MigrateAsync();
        }

        var catalog = new DbContextOptionsBuilder<CatalogDbContext>();
        catalog.ConfigureModuleDb(MigratorConnectionString, CatalogDbContext.SchemaName);
        await using (var catalogContext = new CatalogDbContext(catalog.Options, tenantContext))
        {
            await catalogContext.Database.MigrateAsync();
        }

        var scheduling = new DbContextOptionsBuilder<SchedulingDbContext>();
        scheduling.ConfigureModuleDb(MigratorConnectionString, SchedulingDbContext.SchemaName);
        await using (var schedulingContext = new SchedulingDbContext(scheduling.Options, tenantContext))
        {
            await schedulingContext.Database.MigrateAsync();
        }

        var medicalRecords = new DbContextOptionsBuilder<MedicalRecordsDbContext>();
        medicalRecords.ConfigureModuleDb(MigratorConnectionString, MedicalRecordsDbContext.SchemaName);
        await using (var medicalRecordsContext = new MedicalRecordsDbContext(medicalRecords.Options, tenantContext))
        {
            await medicalRecordsContext.Database.MigrateAsync();
        }

        var payments = new DbContextOptionsBuilder<PaymentsDbContext>();
        payments.ConfigureModuleDb(MigratorConnectionString, PaymentsDbContext.SchemaName);
        await using (var paymentsContext = new PaymentsDbContext(payments.Options, tenantContext))
        {
            await paymentsContext.Database.MigrateAsync();
        }

        var indicators = new DbContextOptionsBuilder<IndicatorsDbContext>();
        indicators.ConfigureModuleDb(MigratorConnectionString, IndicatorsDbContext.SchemaName);
        await using (var indicatorsContext = new IndicatorsDbContext(indicators.Options, tenantContext))
        {
            await indicatorsContext.Database.MigrateAsync();
        }

        var notifications = new DbContextOptionsBuilder<NotificationsDbContext>();
        notifications.ConfigureModuleDb(MigratorConnectionString, NotificationsDbContext.SchemaName);
        await using (var notificationsContext = new NotificationsDbContext(notifications.Options, tenantContext))
        {
            await notificationsContext.Database.MigrateAsync();
        }

        var dentistry = new DbContextOptionsBuilder<DentistryDbContext>();
        dentistry.ConfigureModuleDb(MigratorConnectionString, DentistryDbContext.SchemaName);
        await using (var dentistryContext = new DentistryDbContext(dentistry.Options, tenantContext))
        {
            await dentistryContext.Database.MigrateAsync();
        }

        var audit = new DbContextOptionsBuilder<AuditDbContext>();
        audit.ConfigureModuleDb(MigratorConnectionString, AuditDbContext.SchemaName);
        await using (var auditContext = new AuditDbContext(audit.Options, tenantContext))
        {
            await auditContext.Database.MigrateAsync();
        }

        // Last: the platform views read tables of every other module.
        var platform = new DbContextOptionsBuilder<PlatformDbContext>();
        platform.ConfigureModuleDb(MigratorConnectionString, PlatformDbContext.SchemaName);
        await using var platformContext = new PlatformDbContext(platform.Options, tenantContext);
        await platformContext.Database.MigrateAsync();
    }

    private async Task SeedUnitsAsync(Guid tenantId, IReadOnlyList<Guid> unitIds)
    {
        // The owner role is also subject to FORCE RLS, so it must act inside a tenant.
        await using var context = CreateContext(MigratorConnectionString, tenantId);
        foreach (var unitId in unitIds)
        {
            context.Units.Add(new Unit { Id = unitId, TenantId = tenantId, Name = $"Unit {unitId}", CreatedAt = DateTimeOffset.UtcNow });
        }

        await context.SaveChangesAsync();
    }

    private string Connection(string user, string password)
    {
        var builder = new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString())
        {
            Username = user,
            Password = password,
        };
        return builder.ConnectionString;
    }
}
