using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Scheduling;

/// <summary>Modulo AGE.</summary>
public static class SchedulingModule
{
    public static IServiceCollection AddSchedulingModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("AGE", IsSpecialty: false));
        return services;
    }
}
