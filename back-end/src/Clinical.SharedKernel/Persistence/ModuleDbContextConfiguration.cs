using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.SharedKernel.Persistence;

public static class ModuleDbContextConfiguration
{
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    /// <summary>Single place that wires Npgsql, the schema history table and the tenant interceptor.</summary>
    public static DbContextOptionsBuilder ConfigureModuleDb(
        this DbContextOptionsBuilder options,
        string connectionString,
        string schema,
        TenantConnectionInterceptor? tenantInterceptor = null)
    {
        options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable, schema));
        if (tenantInterceptor is not null)
        {
            options.AddInterceptors(tenantInterceptor);
        }

        return options;
    }

    public static IServiceCollection AddModuleDbContext<TContext>(
        this IServiceCollection services,
        string schema,
        string connectionName = "Postgres")
        where TContext : ModuleDbContext
    {
        services.TryAddScoped<TenantContext>();
        services.TryAddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.TryAddScoped<TenantConnectionInterceptor>();
        services.AddDbContext<TContext>((sp, options) =>
            options.ConfigureModuleDb(
                sp.GetRequiredService<IConfiguration>().GetConnectionString(connectionName) ?? string.Empty,
                schema,
                sp.GetRequiredService<TenantConnectionInterceptor>()));
        return services;
    }
}
