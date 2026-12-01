using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Indicators;

/// <summary>Modulo IND.</summary>
public static class IndicatorsModule
{
    public static IServiceCollection AddIndicatorsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("IND", IsSpecialty: false));
        return services;
    }
}
