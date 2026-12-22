using Clinical.Patients.Contracts;
using Clinical.Patients.Persistence;
using Clinical.Patients.Registry;
using Clinical.Patients.Security;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.Patients;

/// <summary>PAC module.</summary>
public static class PatientsModule
{
    public static IServiceCollection AddPatientsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("PAC", IsSpecialty: false));
        services.AddModuleDbContext<PatientsDbContext>(PatientsDbContext.SchemaName);
        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions<PatientSecurityOptions>().BindConfiguration(PatientSecurityOptions.Section);
        services.AddSingleton<IFieldProtector, FieldProtector>();
        services.AddScoped<ClinicCalendar>();
        services.AddScoped<IPatientDirectory, PatientDirectory>();
        return services;
    }
}
