using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Catalog;

/// <summary>Modulo CAT.</summary>
public static class CatalogModule
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("CAT", IsSpecialty: false));
        return services;
    }
}
