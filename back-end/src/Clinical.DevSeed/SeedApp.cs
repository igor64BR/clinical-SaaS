using Clinical.Identity;
using Clinical.Identity.Persistence;
using Clinical.Organizations.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.Configuration;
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

        builder.Services.AddModuleDbContext<OrganizationsDbContext>(OrganizationsDbContext.SchemaName, "Migrator");
        builder.Services.AddModuleDbContext<IdentityDbContext>(IdentityDbContext.SchemaName, "Migrator");
        builder.Services.AddIdentityAccounts();
        builder.Services.AddSingleton<IDevSeeder, OrganizationsSeeder>();
        builder.Services.AddSingleton<IDevSeeder, IdentitySeeder>();

        using var host = builder.Build();
        foreach (var seeder in host.Services.GetServices<IDevSeeder>().OrderBy(s => s.Order))
        {
            await seeder.SeedAsync(host.Services, cancellationToken);
            await Console.Out.WriteLineAsync($"Seeded {seeder.Name}");
        }

        return 0;
    }
}
