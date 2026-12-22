using Clinical.Catalog;
using Clinical.Catalog.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>A few dental services per organization, enabled for the seeded clinician of organization 1. Ids are stable across runs.</summary>
public sealed class CatalogSeeder : IDevSeeder
{
    private static readonly DateTimeOffset SeedMoment = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly (string Key, string Name, int Minutes, decimal Price)[] Services =
    [
        ("evaluation", "Avaliação odontológica", 30, 120m),
        ("cleaning", "Limpeza e profilaxia", 45, 180m),
        ("filling", "Restauração", 60, 250m),
        ("whitening", "Clareamento", 90, 800m),
    ];

    public static Guid ServiceId(int tenantIndex, string key) => DeterministicGuid.Create($"catalog:tenant:{tenantIndex}:service:{key}");

    public string Name => "catalog";

    public int Order => 400;

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        for (var tenantIndex = 1; tenantIndex <= 2; tenantIndex++)
        {
            var tenantId = OrganizationsSeeder.TenantId(tenantIndex);
            var clinician = IdentitySeeder.UserId("clinico");
            var unitId = OrganizationsSeeder.UnitId(tenantIndex, 1);

            await using var scope = services.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
            var context = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

            foreach (var (key, name, minutes, price) in Services)
            {
                var id = ServiceId(tenantIndex, key);
                if (await context.Services.AnyAsync(s => s.Id == id, cancellationToken))
                {
                    continue;
                }

                context.Services.Add(new Service
                {
                    Id = id,
                    TenantId = tenantId,
                    Name = name,
                    NameKey = name.ToLowerInvariant(),
                    DurationMinutes = minutes,
                    Price = price,
                    CreatedAt = SeedMoment,
                });
                if (tenantIndex != 1)
                {
                    continue; // The seeded clinician belongs to organization 1 only.
                }

                context.ServiceClinicians.Add(new ServiceClinician
                {
                    Id = DeterministicGuid.Create($"catalog:tenant:{tenantIndex}:service:{key}:clinician"),
                    TenantId = tenantId,
                    ServiceId = id,
                    UnitId = unitId,
                    ClinicianUserId = clinician,
                });
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
