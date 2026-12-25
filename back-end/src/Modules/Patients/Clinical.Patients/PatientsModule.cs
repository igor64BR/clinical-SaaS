using Clinical.Identity.Contracts;
using Clinical.Patients.Contracts;
using Clinical.Patients.Persistence;
using Clinical.Patients.Privacy;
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
        services.AddOptions<PrivacyOptions>().BindConfiguration(PrivacyOptions.Section);
        services.AddScoped<IPatientAccountLinks, PatientAccountLinks>();
        services.AddScoped<SubjectResolver>();
        services.AddScoped<ExportService>();
        services.AddScoped<ErasureService>();
        services.AddScoped<PrivacyRequestService>();
        services.AddOptions<ExportPurgeOptions>().BindConfiguration(ExportPurgeOptions.Section);
        services.AddSingleton<ExportPurger>();
        services.AddHostedService<ExportPurgeService>();
        return services;
    }
}
