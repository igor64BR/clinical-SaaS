using Clinical.Platform.Persistence;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Platform;

/// <summary>PLT module: cross-tenant reads of the super admin. Only through the <c>clinical_platform</c> role and the aggregated <c>platform.*_v</c> views.</summary>
public static class PlatformModule
{
    /// <summary>Connection string name of the read-only platform role (BYPASSRLS, SELECT only).</summary>
    public const string ConnectionName = "PostgresPlatform";

    public static IServiceCollection AddPlatformModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("PLT", IsSpecialty: false));
        services.AddModuleDbContext<PlatformDbContext>(PlatformDbContext.SchemaName, ConnectionName);
        services.AddScoped<PlatformIndicatorsService>();
        return services;
    }
}
