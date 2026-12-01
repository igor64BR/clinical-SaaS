using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Payments;

/// <summary>Modulo PAG.</summary>
public static class PaymentsModule
{
    public static IServiceCollection AddPaymentsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("PAG", IsSpecialty: false));
        return services;
    }
}
