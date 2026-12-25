using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Clinical.SharedKernel.Persistence;

/// <summary>Base context of a module: own schema, tenant query filter and shared conventions.</summary>
public abstract partial class ModuleDbContext(DbContextOptions options, ITenantContext tenantContext) : DbContext(options)
{
    /// <summary>Postgres schema owned by the module.</summary>
    protected abstract string Schema { get; }

    /// <summary>Tenant used by the global query filter. Null matches no tenant-owned row.</summary>
    protected Guid? CurrentTenantId => tenantContext.TenantId;

    protected abstract void ConfigureModule(ModelBuilder modelBuilder);

    protected sealed override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        ConfigureModule(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            if (typeof(ITenantOwned).IsAssignableFrom(entityType.ClrType))
            {
                ApplyTenantFilterMethod.MakeGenericMethod(entityType.ClrType).Invoke(this, [modelBuilder]);
            }

            ApplySnakeCase(entityType);
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<decimal>().HavePrecision(12, 2);

    private static readonly System.Reflection.MethodInfo ApplyTenantFilterMethod =
        typeof(ModuleDbContext).GetMethod(nameof(ApplyTenantFilter), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;

    private void ApplyTenantFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantOwned =>
        modelBuilder.Entity<TEntity>().HasQueryFilter(entity => entity.TenantId == CurrentTenantId);

    private static void ApplySnakeCase(IMutableEntityType entityType)
    {
        if (entityType.GetTableName() is { } table)
        {
            entityType.SetTableName(ToSnakeCase(table));
        }

        foreach (var property in entityType.GetProperties())
        {
            // An explicit name (for example the xmin system column) is kept as configured.
            if (property.GetColumnName() == property.Name)
            {
                property.SetColumnName(ToSnakeCase(property.Name));
            }
        }

        foreach (var key in entityType.GetKeys())
        {
            key.SetName(ToSnakeCase(key.GetName() ?? string.Empty));
        }

        foreach (var index in entityType.GetIndexes())
        {
            index.SetDatabaseName(ToSnakeCase(index.GetDatabaseName() ?? string.Empty));
        }

        foreach (var foreignKey in entityType.GetForeignKeys())
        {
            foreignKey.SetConstraintName(ToSnakeCase(foreignKey.GetConstraintName() ?? string.Empty));
        }
    }

    private static string ToSnakeCase(string name) =>
        WordBoundary().Replace(name, "$1_$2").ToLowerInvariant();

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex WordBoundary();
}
