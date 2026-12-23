using Clinical.Dentistry.Anamnesis;
using Clinical.MedicalRecords.Contracts;
using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Dentistry;

/// <summary>ODO module.</summary>
public static class DentistryModule
{
    public static IServiceCollection AddDentistryModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("ODO", IsSpecialty: true));
        services.AddSingleton<IAnamnesisTemplate, DentistryAnamnesisTemplate>();
        return services;
    }
}
