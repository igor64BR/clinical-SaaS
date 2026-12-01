using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Scheduling;

/// <summary>AGE module.</summary>
public static class SchedulingModule
{
    public static IServiceCollection AddSchedulingModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("AGE", IsSpecialty: false));
        return services;
    }
}
