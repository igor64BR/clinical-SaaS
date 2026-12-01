using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Identity;

/// <summary>IAM module.</summary>
public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("IAM", IsSpecialty: false));
        return services;
    }
}
