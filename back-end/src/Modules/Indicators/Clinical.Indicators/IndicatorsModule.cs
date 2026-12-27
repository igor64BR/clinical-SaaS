using Clinical.Indicators.Persistence;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.Indicators;

/// <summary>IND module.</summary>
public static class IndicatorsModule
{
    public static IServiceCollection AddIndicatorsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("IND", IsSpecialty: false));
        services.AddModuleDbContext<IndicatorsDbContext>(IndicatorsDbContext.SchemaName);
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IndicatorsService>();
        return services;
    }
}
