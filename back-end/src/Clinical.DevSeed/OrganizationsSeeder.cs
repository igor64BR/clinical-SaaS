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

    /// <summary>Valid (check digits) fake CNPJs, one per seeded tenant.</summary>
    private static readonly string[] SeedCnpjs = ["11222333000181", "11444777000161"];

    public static Guid TenantId(int tenantIndex) => DeterministicGuid.Create($"organizations:tenant:{tenantIndex}");

    public static Guid UnitId(int tenantIndex, int unitIndex) =>
        DeterministicGuid.Create($"organizations:tenant:{tenantIndex}:unit:{unitIndex}");

    public string Name => "organizations";

    public int Order => 100;

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var faker = new Faker("pt_BR") { Random = new Randomizer(RandomSeed) };
        var now = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var plan = Enumerable.Range(1, TenantCount)
            .Select(tenantIndex => (
                Id: TenantId(tenantIndex),
                Name: faker.Company.CompanyName().Replace(" and ", " e "),
                Cnpj: SeedCnpjs[tenantIndex - 1],
                Slug: $"clinica-{tenantIndex}",
                Units: Enumerable.Range(1, UnitsPerTenant)
                    .Select(unitIndex => (
                        Id: UnitId(tenantIndex, unitIndex),
                        Name: $"Unidade {faker.Address.City()}",
                        Address: (Street: faker.Address.StreetName(), Number: faker.Random.Number(10, 999).ToString(System.Globalization.CultureInfo.InvariantCulture), District: faker.Address.County(), City: faker.Address.City())))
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
                    row = new Tenant { Id = tenant.Id, CreatedAt = now };
                    context.Tenants.Add(row);
                }

                row.Name = tenant.Name;
                row.LegalName = $"{tenant.Name} LTDA";
                row.Cnpj = tenant.Cnpj;
                row.Slug = tenant.Slug;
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
                    row = new Unit { Id = unit.Id, TenantId = tenant.Id, CreatedAt = now };
                    context.Units.Add(row);
                }

                row.Name = unit.Name;
                row.Cep = "01310100";
                row.Street = unit.Address.Street;
                row.Number = unit.Address.Number;
                row.District = unit.Address.District;
                row.City = unit.Address.City;
                row.State = "SP";
                row.Phone = "+551133334444";
                row.WhatsApp = "+5511987654321";
                row.TimeZone = "America/Sao_Paulo";
                row.Specialty = "dentistry";
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
