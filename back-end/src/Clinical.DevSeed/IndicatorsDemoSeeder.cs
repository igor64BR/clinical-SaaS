using Clinical.Payments;
using Clinical.Payments.Persistence;
using Clinical.Scheduling;
using Clinical.Scheduling.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>
/// Past appointments of the seeded clinician of organization 1 with charges and payments, so the indicators dashboard has data.
/// Dates run backwards from the day of the first seed (about five months of weekdays). Ids are stable; a second run changes nothing.
/// </summary>
public sealed class IndicatorsDemoSeeder : IDevSeeder
{
    private const int DaysBack = 150;

    private static readonly (string Key, string Name, int Minutes, long PriceCents)[] Services =
    [
        ("evaluation", "Avaliação odontológica", 30, 12_000),
        ("cleaning", "Limpeza e profilaxia", 45, 18_000),
        ("filling", "Restauração", 60, 25_000),
        ("whitening", "Clareamento", 90, 80_000),
    ];

    private static readonly (string Name, int Hour, int Minute)[] Slots = [("morning", 10, 0), ("afternoon", 14, 0), ("late", 15, 30)];

    public string Name => "indicators-demo";

    public int Order => 660;

    private static Guid Id(string kind, int day, string slot) => DeterministicGuid.Create($"indicators-demo:tenant:1:{kind}:{day}:{slot}");

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var tenantId = OrganizationsSeeder.TenantId(1);
        var unitId = OrganizationsSeeder.UnitId(1, 1);
        var clinician = IdentitySeeder.UserId("clinico");
        var secretary = IdentitySeeder.UserId("secretaria");
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime);

        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var scheduling = scope.ServiceProvider.GetRequiredService<SchedulingDbContext>();
        var payments = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();

        // Weekends are skipped, so no single id works as a marker: remember what exists and add only the rest.
        var existing = (await scheduling.Appointments.Select(a => a.Id).ToListAsync(cancellationToken)).ToHashSet();

        for (var back = 1; back <= DaysBack; back++)
        {
            var date = today.AddDays(-back);
            if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                continue;
            }

            for (var slotIndex = 0; slotIndex < Slots.Length; slotIndex++)
            {
                if ((slotIndex == 1 && back % 2 != 0) || (slotIndex == 2 && back % 3 != 0))
                {
                    continue;
                }

                var (slot, hour, minute) = Slots[slotIndex];
                var service = Services[(back + slotIndex) % Services.Length];
                var local = date.ToDateTime(new TimeOnly(hour, minute), DateTimeKind.Unspecified);
                var startsAt = new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
                var status = ((back + slotIndex) % 10) switch
                {
                    3 => AppointmentStatus.CancelledByPatient,
                    7 => AppointmentStatus.CancelledByClinic,
                    9 => AppointmentStatus.NoShow,
                    _ => AppointmentStatus.Completed,
                };
                var patient = PatientsSeeder.PatientId(1, $"adult{1 + ((back + slotIndex) % 4)}");
                var appointmentId = Id("appointment", back, slot);
                if (existing.Contains(appointmentId))
                {
                    continue;
                }

                scheduling.Appointments.Add(new Appointment
                {
                    Id = appointmentId,
                    TenantId = tenantId,
                    UnitId = unitId,
                    ClinicianUserId = clinician,
                    PatientId = patient,
                    ServiceId = CatalogSeeder.ServiceId(1, service.Key),
                    ServiceName = service.Name,
                    StartsAt = startsAt,
                    EndsAt = startsAt.AddMinutes(service.Minutes),
                    Status = status,
                    CreatedAt = startsAt.AddDays(-5),
                    CreatedBy = secretary,
                });

                if (status != AppointmentStatus.Completed)
                {
                    continue;
                }

                var chargeId = Id("charge", back, slot);
                var paidCents = back % 5 == 0 ? service.PriceCents / 2 : service.PriceCents;
                payments.Charges.Add(new Charge
                {
                    Id = chargeId,
                    TenantId = tenantId,
                    UnitId = unitId,
                    AppointmentId = appointmentId,
                    PatientId = patient,
                    ServiceId = CatalogSeeder.ServiceId(1, service.Key),
                    ServiceName = service.Name,
                    AmountCents = service.PriceCents,
                    CreatedAt = startsAt,
                    CreatedBy = secretary,
                });
                var paymentId = Id("payment", back, slot);
                payments.Payments.Add(new Payment
                {
                    Id = paymentId,
                    TenantId = tenantId,
                    ChargeId = chargeId,
                    Method = back % 2 == 0 ? PaymentMethod.PixOffline : PaymentMethod.CardMachineCredit,
                    AmountCents = paidCents,
                    RecordedAt = startsAt.AddMinutes(service.Minutes),
                    RecordedBy = secretary,
                });
                if (back % 11 == 0)
                {
                    payments.Refunds.Add(new Refund
                    {
                        Id = Id("refund", back, slot),
                        TenantId = tenantId,
                        PaymentId = paymentId,
                        AmountCents = paidCents / 10,
                        Reason = "Desconto concedido depois do atendimento",
                        RefundedAt = startsAt.AddMinutes(service.Minutes + 10),
                        RefundedBy = secretary,
                    });
                }
            }
        }

        await scheduling.SaveChangesAsync(cancellationToken);
        await payments.SaveChangesAsync(cancellationToken);
    }
}
