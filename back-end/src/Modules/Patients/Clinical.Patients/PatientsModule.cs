using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Patients;

/// <summary>PAC module.</summary>
public static class PatientsModule
{
    public static IServiceCollection AddPatientsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("PAC", IsSpecialty: false));
        return services;
    }
}
