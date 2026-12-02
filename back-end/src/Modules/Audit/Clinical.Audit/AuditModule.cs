using Clinical.Audit.Contracts;
using Clinical.Audit.Persistence;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Audit;

/// <summary>AUD module.</summary>
public static class AuditModule
{
    public static IServiceCollection AddAuditModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("AUD", IsSpecialty: false));
        services.AddModuleDbContext<AuditDbContext>(AuditDbContext.SchemaName);
        services.AddScoped<IAccessDeniedRecorder, AccessDeniedRecorder>();
        return services;
    }
}
