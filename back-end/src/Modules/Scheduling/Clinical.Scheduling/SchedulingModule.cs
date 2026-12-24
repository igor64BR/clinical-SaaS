using Clinical.Scheduling.Appointments;
using Clinical.Scheduling.Contracts;
using Clinical.Scheduling.Persistence;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.Scheduling;

/// <summary>AGE module.</summary>
public static class SchedulingModule
{
    public static IServiceCollection AddSchedulingModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("AGE", IsSpecialty: false));
        services.AddModuleDbContext<SchedulingDbContext>(SchedulingDbContext.SchemaName);
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<SchedulingAccess>();
        services.AddScoped<AppointmentNotifications>();
        services.AddScoped<IAppointmentDirectory, AppointmentDirectory>();
        return services;
    }
}
