using Clinical.Payments;
using Clinical.Payments.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>Charge of the seeded completed appointment of organization 1: R$ 150,00, R$ 100,00 in cash and R$ 20,00 of it refunded. Fake data; ids are stable across runs.</summary>
public sealed class PaymentsSeeder : IDevSeeder
{
    private static readonly DateTimeOffset SeedMoment = new(2026, 1, 5, 12, 40, 0, TimeSpan.Zero);

    public static Guid ChargeId { get; } = DeterministicGuid.Create("payments:tenant:1:charge:completed");

    public static Guid PaymentId { get; } = DeterministicGuid.Create("payments:tenant:1:payment:cash");

    public static Guid RefundId { get; } = DeterministicGuid.Create("payments:tenant:1:refund:partial");

    public string Name => "payments";

    public int Order => 650;

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var tenantId = OrganizationsSeeder.TenantId(1);
        var secretary = IdentitySeeder.UserId("secretaria");

        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var context = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();

        // Insert-only tables: seed once, never update.
        if (await context.Charges.AnyAsync(charge => charge.Id == ChargeId, cancellationToken))
        {
            return;
        }

        context.Charges.Add(new Charge
        {
            Id = ChargeId,
            TenantId = tenantId,
            UnitId = OrganizationsSeeder.UnitId(1, 1),
            AppointmentId = SchedulingSeeder.AppointmentId,
            PatientId = PatientsSeeder.PatientId(1, "adult1"),
            ServiceId = CatalogSeeder.ServiceId(1, "evaluation"),
            ServiceName = "Avaliação odontológica",
            AmountCents = 15_000,
            CreatedAt = SeedMoment,
            CreatedBy = secretary,
        });
        context.Payments.Add(new Payment
        {
            Id = PaymentId,
            TenantId = tenantId,
            ChargeId = ChargeId,
            Method = PaymentMethod.Cash,
            AmountCents = 10_000,
            Note = "Sinal pago no balcão",
            RecordedAt = SeedMoment,
            RecordedBy = secretary,
        });
        context.Refunds.Add(new Refund
        {
            Id = RefundId,
            TenantId = tenantId,
            PaymentId = PaymentId,
            AmountCents = 2_000,
            Reason = "Desconto concedido depois do atendimento",
            RefundedAt = SeedMoment.AddMinutes(5),
            RefundedBy = secretary,
        });
        await context.SaveChangesAsync(cancellationToken);
    }
}
