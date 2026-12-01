using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.PublicSearch;

/// <summary>BUS module.</summary>
public static class PublicSearchModule
{
    public static IServiceCollection AddPublicSearchModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("BUS", IsSpecialty: false));
        return services;
    }
}
