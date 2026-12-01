using Clinical.SharedKernel.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Notifications;

/// <summary>Modulo NOT.</summary>
public static class NotificationsModule
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("NOT", IsSpecialty: false));
        return services;
    }
}
