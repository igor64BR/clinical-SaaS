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
                if (await context.WorkingHours.AnyAsync(hour => hour.Id == id, cancellationToken))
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
                    StartTime = blocks[block].Start,
                    EndTime = blocks[block].End,
                });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
