using Clinical.Organizations.Contracts;
using Clinical.Organizations.Persistence;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Organizations;

/// <summary>ORG module.</summary>
public static class OrganizationsModule
{
    public static IServiceCollection AddOrganizationsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("ORG", IsSpecialty: false));
        services.AddModuleDbContext<OrganizationsDbContext>(OrganizationsDbContext.SchemaName);
        services.AddScoped<IUnitDirectory, UnitDirectory>();
        return services;
    }
}
