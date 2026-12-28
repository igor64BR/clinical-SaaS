using Clinical.Scheduling;
using Clinical.Scheduling.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>Weekly working hours (Monday to Friday, 08-12 and 14-18) of the seeded clinician of organization 1. Ids are stable across runs.</summary>
public sealed class SchedulingSeeder : IDevSeeder
{
    public static Guid HourId(int weekday, int block) => DeterministicGuid.Create($"scheduling:tenant:1:clinico:hour:{weekday}:{block}");

    /// <summary>Past completed appointment of the seeded patient: the medical record scope (RN-23) needs one.</summary>
    public static Guid AppointmentId { get; } = DeterministicGuid.Create("scheduling:tenant:1:clinico:appointment:completed");

    public string Name => "scheduling";

    public int Order => 500;

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var tenantId = OrganizationsSeeder.TenantId(1);
        var unitId = OrganizationsSeeder.UnitId(1, 1);
        var clinician = IdentitySeeder.UserId("clinico");

        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var context = scope.ServiceProvider.GetRequiredService<SchedulingDbContext>();

        for (var weekday = (int)DayOfWeek.Monday; weekday <= (int)DayOfWeek.Friday; weekday++)
        {
            (TimeOnly Start, TimeOnly End)[] blocks = [(new TimeOnly(8, 0), new TimeOnly(12, 0)), (new TimeOnly(14, 0), new TimeOnly(18, 0))];
            for (var block = 0; block < blocks.Length; block++)
            {
                var id = HourId(weekday, block);
                var start = blocks[block].Start;
                if (await context.WorkingHours.AnyAsync(
                    hour => hour.Id == id || (hour.UnitId == unitId && hour.ClinicianUserId == clinician && hour.Weekday == weekday && hour.StartTime == start),
                    cancellationToken))
                {
                    continue;
                }

                context.WorkingHours.Add(new WorkingHour
                {
                    Id = id,
                    TenantId = tenantId,
                    UnitId = unitId,
                    ClinicianUserId = clinician,
                    Weekday = weekday,
                    StartTime = start,
                    EndTime = blocks[block].End,
                });
            }
        }

        if (!await context.Appointments.AnyAsync(appointment => appointment.Id == AppointmentId, cancellationToken))
        {
            var startsAt = new DateTimeOffset(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);
            context.Appointments.Add(new Appointment
            {
                Id = AppointmentId,
                TenantId = tenantId,
                UnitId = unitId,
                ClinicianUserId = clinician,
                PatientId = PatientsSeeder.PatientId(1, "adult1"),
                ServiceId = CatalogSeeder.ServiceId(1, "evaluation"),
                ServiceName = "Avaliação odontológica",
                StartsAt = startsAt,
                EndsAt = startsAt.AddMinutes(30),
                Status = AppointmentStatus.Completed,
                CreatedAt = startsAt.AddDays(-7),
                CreatedBy = clinician,
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
