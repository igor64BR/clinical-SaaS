using Clinical.MedicalRecords.Contracts;
using Clinical.MedicalRecords.Persistence;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Clinical.SharedKernel.Privacy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.MedicalRecords;

/// <summary>PRO module.</summary>
public static class MedicalRecordsModule
{
    public static IServiceCollection AddMedicalRecordsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("PRO", IsSpecialty: false));
        services.AddModuleDbContext<MedicalRecordsDbContext>(MedicalRecordsDbContext.SchemaName);
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<MedicalRecordAccess>();
        services.AddScoped<IClinicalScopeGuard>(sp => sp.GetRequiredService<MedicalRecordAccess>());
        services.AddScoped<IEvolutionDirectory, EvolutionDirectory>();
        services.AddScoped<IPatientDataSource, MedicalRecordDataSource>();
        return services;
    }
}
