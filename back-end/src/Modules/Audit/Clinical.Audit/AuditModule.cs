using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Audit;

/// <summary>AUD module.</summary>
public static class AuditModule
{
    public static IServiceCollection AddAuditModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("AUD", IsSpecialty: false));
        return services;
    }
}
