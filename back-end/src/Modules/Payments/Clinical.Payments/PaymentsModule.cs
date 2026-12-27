using Clinical.Payments.Persistence;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Clinical.SharedKernel.Privacy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinical.Payments;

/// <summary>PAG module.</summary>
public static class PaymentsModule
{
    public static IServiceCollection AddPaymentsModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("PAG", IsSpecialty: false));
        services.AddModuleDbContext<PaymentsDbContext>(PaymentsDbContext.SchemaName);
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ChargeService>();
        services.AddScoped<Contracts.IRefundDirectory, RefundDirectory>();
        services.AddScoped<Contracts.IRevenueDirectory, RevenueDirectory>();
        services.AddScoped<PendingRefundService>();
        services.AddScoped<IPatientDataSource, PaymentDataSource>();
        return services;
    }
}
