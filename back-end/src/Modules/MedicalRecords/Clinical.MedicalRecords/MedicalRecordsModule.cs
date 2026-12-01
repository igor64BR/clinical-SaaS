using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.MedicalRecords;

/// <summary>PRO module.</summary>
public static class MedicalRecordsModule
{
    public static IServiceCollection AddMedicalRecordsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("PRO", IsSpecialty: false));
        return services;
    }
}
