using Clinical.Catalog.Contracts;
using Clinical.Catalog.Persistence;
using Clinical.Catalog.Services;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.Catalog;

/// <summary>CAT module.</summary>
public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("CAT", IsSpecialty: false));
        services.AddModuleDbContext<CatalogDbContext>(CatalogDbContext.SchemaName);
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICatalogDirectory, CatalogDirectory>();
        return services;
    }
}
