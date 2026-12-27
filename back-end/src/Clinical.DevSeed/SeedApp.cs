using Clinical.Catalog.Persistence;
using Clinical.Dentistry.Persistence;
using Clinical.Identity;
using Clinical.Identity.Persistence;
using Clinical.MedicalRecords.Persistence;
using Clinical.Notifications.Persistence;
using Clinical.Organizations.Persistence;
using Clinical.Patients;
using Clinical.Patients.Persistence;
using Clinical.Patients.Security;
using Clinical.Payments.Persistence;
using Clinical.Scheduling.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Clinical.DevSeed;

public static class SeedApp
{
    private static readonly string[] AllowedEnvironments = [Environments.Development, "Test"];

    /// <summary>Runs every registered seeder. Refuses any environment other than Development and Test.</summary>
    /// <returns>0 on success, non-zero otherwise. Nothing is written when the environment is refused.</returns>
    public static async Task<int> RunAsync(
        string[] args,
        IReadOnlyDictionary<string, string?>? configurationOverrides = null,
        CancellationToken cancellationToken = default)
    {
        var builder = Host.CreateApplicationBuilder(args);
        if (configurationOverrides is not null)
        {
            builder.Configuration.AddInMemoryCollection(configurationOverrides);
        }

        if (!AllowedEnvironments.Contains(builder.Environment.EnvironmentName, StringComparer.OrdinalIgnoreCase))
        {
            await Console.Error.WriteLineAsync(
                $"Refusing to seed in environment '{builder.Environment.EnvironmentName}'. Allowed: {string.Join(", ", AllowedEnvironments)}.");
            return 1;
        }

        // Dev-only keys, same as appsettings.Development.json of the API. Overridable by configuration.
        builder.Configuration.Sources.Insert(0, new MemoryConfigurationSource
        {
            InitialData = new Dictionary<string, string?>
            {
                [$"{PatientSecurityOptions.Section}:EncryptionKey"] = "AQIDBAUGBwgJCgsMDQ4PEBESExQVFhcYGRobHB0eHyA=",
                [$"{PatientSecurityOptions.Section}:BlindIndexKey"] = "ZWZnaGlqa2xtbm9wcXJzdHV2d3h5ent8fX5/gIGCg4Q=",
            }
        });
        builder.Services.AddModuleDbContext<PatientsDbContext>(PatientsDbContext.SchemaName, "Migrator");
        builder.Services.AddOptions<PatientSecurityOptions>().BindConfiguration(PatientSecurityOptions.Section);
        builder.Services.AddSingleton<IFieldProtector, FieldProtector>();
        builder.Services.AddSingleton<IDevSeeder, PatientsSeeder>();
        builder.Services.AddModuleDbContext<CatalogDbContext>(CatalogDbContext.SchemaName, "Migrator");
        builder.Services.AddSingleton<IDevSeeder, CatalogSeeder>();
        builder.Services.AddModuleDbContext<SchedulingDbContext>(SchedulingDbContext.SchemaName, "Migrator");
        builder.Services.AddSingleton<IDevSeeder, SchedulingSeeder>();
        builder.Services.AddModuleDbContext<MedicalRecordsDbContext>(MedicalRecordsDbContext.SchemaName, "Migrator");
        builder.Services.AddSingleton<IDevSeeder, MedicalRecordsSeeder>();
        builder.Services.AddModuleDbContext<PaymentsDbContext>(PaymentsDbContext.SchemaName, "Migrator");
        builder.Services.AddSingleton<IDevSeeder, PaymentsSeeder>();
        builder.Services.AddSingleton<IDevSeeder, IndicatorsDemoSeeder>();
        builder.Services.AddModuleDbContext<NotificationsDbContext>(NotificationsDbContext.SchemaName, "Migrator");
        builder.Services.AddSingleton<IDevSeeder, NotificationsSeeder>();
        builder.Services.AddModuleDbContext<DentistryDbContext>(DentistryDbContext.SchemaName, "Migrator");
        builder.Services.AddSingleton<IDevSeeder, DentistrySeeder>();
        builder.Services.AddSingleton<IDevSeeder, PrivacySeeder>();
        builder.Services.AddModuleDbContext<OrganizationsDbContext>(OrganizationsDbContext.SchemaName, "Migrator");
        builder.Services.AddModuleDbContext<IdentityDbContext>(IdentityDbContext.SchemaName, "Migrator");
        builder.Services.AddIdentityAccounts();
        builder.Services.AddSingleton<IDevSeeder, OrganizationsSeeder>();
        builder.Services.AddSingleton<IDevSeeder, IdentitySeeder>();
        builder.Services.AddSingleton<IDevSeeder, InvitationsSeeder>();
        builder.Services.AddSingleton<IDevSeeder, PlatformSeeder>();

        using var host = builder.Build();
        foreach (var seeder in host.Services.GetServices<IDevSeeder>().OrderBy(s => s.Order))
        {
            await seeder.SeedAsync(host.Services, cancellationToken);
            await Console.Out.WriteLineAsync($"Seeded {seeder.Name}");
        }

        return 0;
    }
}
