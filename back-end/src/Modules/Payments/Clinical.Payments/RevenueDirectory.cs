using Clinical.Payments.Contracts;
using Clinical.Payments.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Payments;

/// <summary>Cross-module revenue total. Runs in its own scope bound to the requested tenant, so RLS applies.</summary>
internal sealed class RevenueDirectory(IServiceScopeFactory scopes) : IRevenueDirectory
{
    public async Task<long> NetPaidCentsAsync(Guid tenantId, IReadOnlyCollection<Guid> appointmentIds, CancellationToken cancellationToken)
    {
        if (appointmentIds.Count == 0)
        {
            return 0;
        }

        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var ids = appointmentIds.ToList();
        var paid = await db.Payments.AsNoTracking()
            .Where(p => db.Charges.Any(c => c.Id == p.ChargeId && c.TenantId == tenantId && ids.Contains(c.AppointmentId)))
            .SumAsync(p => (long?)p.AmountCents, cancellationToken) ?? 0;
        var refunded = await db.Refunds.AsNoTracking()
            .Where(r => db.Payments.Any(p => p.Id == r.PaymentId && db.Charges.Any(c => c.Id == p.ChargeId && c.TenantId == tenantId && ids.Contains(c.AppointmentId))))
            .SumAsync(r => (long?)r.AmountCents, cancellationToken) ?? 0;
        return paid - refunded;
    }
}
