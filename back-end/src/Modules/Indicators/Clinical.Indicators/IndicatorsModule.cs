using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Indicators;

/// <summary>IND module.</summary>
public static class IndicatorsModule
{
    public static IServiceCollection AddIndicatorsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("IND", IsSpecialty: false));
        return services;
    }
}
