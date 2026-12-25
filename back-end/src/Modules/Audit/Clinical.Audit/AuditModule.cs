using Clinical.Audit.Contracts;
using Clinical.Audit.Persistence;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.Audit;

/// <summary>AUD module.</summary>
public static class AuditModule
{
    public static IServiceCollection AddAuditModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("AUD", IsSpecialty: false));
        services.AddModuleDbContext<AuditDbContext>(AuditDbContext.SchemaName);
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IAccessDeniedRecorder, AccessDeniedRecorder>();
        services.AddScoped<IPatientChangeRecorder, PatientChangeRecorder>();
        services.AddScoped<IClinicalAccessRecorder, ClinicalAccessRecorder>();
        services.AddScoped<IPlatformAccessRecorder, PlatformAccessRecorder>();
        services.AddScoped<IAccessLogReader, AccessLogReader>();
        return services;
    }
}
