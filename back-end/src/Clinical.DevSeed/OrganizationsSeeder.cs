using Bogus;
using Clinical.Organizations;
using Clinical.Organizations.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>2 tenants x 2 units. Fake data only; ids and names are the same on every run.</summary>
public sealed class OrganizationsSeeder : IDevSeeder
{
    private const int RandomSeed = 20260101;
    private const int TenantCount = 2;
    private const int UnitsPerTenant = 2;

    public string Name => "organizations";

    public int Order => 100;

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var faker = new Faker("pt_BR") { Random = new Randomizer(RandomSeed) };
        var now = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var plan = Enumerable.Range(1, TenantCount)
            .Select(tenantIndex => (
                Id: DeterministicGuid.Create($"organizations:tenant:{tenantIndex}"),
                Name: faker.Company.CompanyName(),
                Units: Enumerable.Range(1, UnitsPerTenant)
                    .Select(unitIndex => (
                        Id: DeterministicGuid.Create($"organizations:tenant:{tenantIndex}:unit:{unitIndex}"),
                        Name: $"Unidade {faker.Address.City()}"))
                    .ToList()))
            .ToList();

        await using (var scope = services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>();
            foreach (var tenant in plan)
            {
                var row = await context.Tenants.FirstOrDefaultAsync(t => t.Id == tenant.Id, cancellationToken);
                if (row is null)
                {
                    context.Tenants.Add(new Tenant { Id = tenant.Id, Name = tenant.Name, CreatedAt = now });
                }
                else
                {
                    row.Name = tenant.Name;
                }
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        foreach (var tenant in plan)
        {
            // RLS applies to the owner role too, so units are written inside each tenant.
            await using var scope = services.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenant.Id;
            var context = scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>();
            foreach (var unit in tenant.Units)
            {
                var row = await context.Units.FirstOrDefaultAsync(u => u.Id == unit.Id, cancellationToken);
                if (row is null)
                {
                    context.Units.Add(new Unit { Id = unit.Id, TenantId = tenant.Id, Name = unit.Name, CreatedAt = now });
                }
                else
                {
                    row.Name = unit.Name;
                }
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
