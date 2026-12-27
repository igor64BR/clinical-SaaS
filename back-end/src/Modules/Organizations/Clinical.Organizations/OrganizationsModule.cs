using Clinical.Organizations.Contracts;
using Clinical.Organizations.Persistence;
using Clinical.Organizations.Platform;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.Organizations;

/// <summary>ORG module.</summary>
public static class OrganizationsModule
{
    public static IServiceCollection AddOrganizationsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("ORG", IsSpecialty: false));
        services.AddModuleDbContext<OrganizationsDbContext>(OrganizationsDbContext.SchemaName);
        services.AddScoped<IUnitDirectory, UnitDirectory>();
        services.AddScoped<IPublicOrganizationDirectory, PublicOrganizationDirectory>();
        services.AddScoped<IOrganizationStatus, OrganizationStatus>();
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }
}
