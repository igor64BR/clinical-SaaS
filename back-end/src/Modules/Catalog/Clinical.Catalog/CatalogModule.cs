using Clinical.Catalog.Contracts;
using Clinical.Catalog.Persistence;
using Clinical.Catalog.Services;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Catalog;

/// <summary>CAT module.</summary>
public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("CAT", IsSpecialty: false));
        services.AddModuleDbContext<CatalogDbContext>(CatalogDbContext.SchemaName);
        services.AddScoped<ICatalogDirectory, CatalogDirectory>();
        return services;
    }
}
