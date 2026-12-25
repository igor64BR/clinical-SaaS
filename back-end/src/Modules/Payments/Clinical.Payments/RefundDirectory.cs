using Clinical.Payments.Contracts;
using Clinical.Payments.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.Payments;

/// <summary>Cross-module money lookup. Runs in its own scope bound to the requested tenant, so RLS applies.</summary>
internal sealed class RefundDirectory(IServiceScopeFactory scopes) : IRefundDirectory
{
    public async Task<long> NetPaidCentsAsync(Guid tenantId, Guid appointmentId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var paid = await db.Payments.AsNoTracking()
            .Where(p => db.Charges.Any(c => c.Id == p.ChargeId && c.TenantId == tenantId && c.AppointmentId == appointmentId))
            .SumAsync(p => (long?)p.AmountCents, cancellationToken) ?? 0;
        var refunded = await db.Refunds.AsNoTracking()
            .Where(r => db.Payments.Any(p => p.Id == r.PaymentId && db.Charges.Any(c => c.Id == p.ChargeId && c.TenantId == tenantId && c.AppointmentId == appointmentId)))
            .SumAsync(r => (long?)r.AmountCents, cancellationToken) ?? 0;
        return paid - refunded;
    }
}
