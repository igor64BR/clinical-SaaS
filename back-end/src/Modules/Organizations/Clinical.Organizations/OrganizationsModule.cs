using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Organizations;

/// <summary>Modulo ORG.</summary>
public static class OrganizationsModule
{
    public static IServiceCollection AddOrganizationsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("ORG", IsSpecialty: false));
        return services;
    }
}
