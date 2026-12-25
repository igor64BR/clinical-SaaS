using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Clinical.Organizations;
using Clinical.Organizations.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>
/// Extra organizations with realistic names for the super admin screens (list, detail, support, screenshots):
/// 6 clinics across Brazil, one of them suspended, each with units and a small team. Fake data only.
/// </summary>
public sealed class PlatformSeeder : IDevSeeder
{
    private sealed record SeedUnit(string Name, string City, string State, string Street, string Number, string District, string Cep);

    private sealed record SeedMember(string Key, string FullName, string Domain, TeamRole Role, int Unit);

    private sealed record SeedOrg(
        string Key,
        string Name,
        string LegalName,
        string Cnpj,
        string Slug,
        DateTimeOffset CreatedAt,
        DateTimeOffset? SuspendedAt,
        SeedUnit[] Units,
        SeedMember[] Team);

    private static readonly SeedOrg[] Orgs =
    [
        new(
            "sorriso-vivo", "Clínica Sorriso Vivo", "Sorriso Vivo Odontologia LTDA", "41234567000100", "sorriso-vivo",
            new(2026, 1, 12, 13, 0, 0, TimeSpan.Zero), null,
            [
                new("Sorriso Vivo Pinheiros", "São Paulo", "SP", "Rua dos Pinheiros", "812", "Pinheiros", "05422001"),
                new("Sorriso Vivo Moema", "São Paulo", "SP", "Alameda dos Maracatins", "420", "Moema", "04089000"),
                new("Sorriso Vivo Santo André", "Santo André", "SP", "Avenida Industrial", "1500", "Jardim", "09080500"),
            ],
            [
                new("marina.duarte", "Marina Duarte", "sorrisovivo.test", TeamRole.Admin, 1),
                new("rafael.nogueira", "Dr. Rafael Nogueira", "sorrisovivo.test", TeamRole.Clinician, 1),
                new("paula.siqueira", "Paula Siqueira", "sorrisovivo.test", TeamRole.Secretary, 2),
            ]),
        new(
            "odonto-vida", "Odonto Vida", "Odonto Vida Serviços Odontológicos LTDA", "51423389000119", "odonto-vida",
            new(2026, 1, 28, 14, 30, 0, TimeSpan.Zero), null,
            [
                new("Odonto Vida Batel", "Curitiba", "PR", "Avenida Batel", "1230", "Batel", "80420090"),
                new("Odonto Vida Água Verde", "Curitiba", "PR", "Rua Pedro Américo", "95", "Água Verde", "80620040"),
            ],
            [
                new("carlos.lemos", "Carlos Henrique Lemos", "odontovida.test", TeamRole.Admin, 1),
                new("beatriz.tanaka", "Dra. Beatriz Tanaka", "odontovida.test", TeamRole.Clinician, 1),
            ]),
        new(
            "dental-moreira", "Instituto Dental Moreira", "Moreira & Associados Odontologia S/S", "62398745000108", "dental-moreira",
            new(2026, 2, 9, 12, 15, 0, TimeSpan.Zero), null,
            [
                new("Moreira Savassi", "Belo Horizonte", "MG", "Rua Pernambuco", "1100", "Savassi", "30130151"),
            ],
            [
                new("fernanda.moreira", "Fernanda Moreira", "dentalmoreira.test", TeamRole.Admin, 1),
                new("gustavo.moreira", "Dr. Gustavo Moreira", "dentalmoreira.test", TeamRole.Clinician, 1),
                new("luciana.prates", "Luciana Prates", "dentalmoreira.test", TeamRole.Secretary, 1),
            ]),
        new(
            "bem-dentes", "Bem Dentes Saúde Bucal", "Bem Dentes Saúde Bucal LTDA", "73845162000102", "bem-dentes",
            new(2026, 2, 16, 15, 0, 0, TimeSpan.Zero), new(2026, 3, 2, 17, 45, 0, TimeSpan.Zero),
            [
                new("Bem Dentes Centro", "Salvador", "BA", "Avenida Sete de Setembro", "2210", "Centro", "40060001"),
            ],
            [
                new("rogerio.alves", "Rogério Alves", "bemdentes.test", TeamRole.Admin, 1),
            ]),
        new(
            "helena-prado", "Clínica Dra. Helena Prado", "Helena Prado Odontologia LTDA", "84912673000108", "helena-prado",
            new(2026, 2, 24, 13, 40, 0, TimeSpan.Zero), null,
            [
                new("Helena Prado Moinhos", "Porto Alegre", "RS", "Rua Padre Chagas", "66", "Moinhos de Vento", "90570080"),
            ],
            [
                new("helena.prado", "Dra. Helena Prado", "helenaprado.test", TeamRole.Admin, 1),
            ]),
        new(
            "odontocare-campinas", "OdontoCare Campinas", "OdontoCare Campinas Clínica Odontológica LTDA", "95731824000148", "odontocare-campinas",
            new(2026, 3, 4, 16, 20, 0, TimeSpan.Zero), null,
            [
                new("OdontoCare Cambuí", "Campinas", "SP", "Rua Coronel Quirino", "310", "Cambuí", "13025002"),
                new("OdontoCare Taquaral", "Campinas", "SP", "Avenida Orosimbo Maia", "980", "Vila Itapura", "13010211"),
            ],
            [
                new("juliana.pires", "Juliana Pires", "odontocare.test", TeamRole.Admin, 1),
                new("andre.castro", "Dr. André Castro", "odontocare.test", TeamRole.Clinician, 2),
            ]),
    ];

    public string Name => "platform";

    public int Order => 250;

    public static Guid TenantId(string key) => DeterministicGuid.Create($"platform:tenant:{key}");

    public static Guid UnitId(string key, int unit) => DeterministicGuid.Create($"platform:tenant:{key}:unit:{unit}");

    private static Guid UserId(string key) => DeterministicGuid.Create($"platform:user:{key}");

    private static string EmailOf(SeedMember member) => $"{member.Key}@{member.Domain}";

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        await SeedTenantsAsync(services, cancellationToken);
        foreach (var org in Orgs)
        {
            await SeedUnitsAsync(services, org, cancellationToken);
        }

        await SeedUsersAsync(services);
        foreach (var org in Orgs)
        {
            await SeedMembershipsAsync(services, org, cancellationToken);
        }
    }

    private static async Task SeedTenantsAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>();
        foreach (var org in Orgs)
        {
            var id = TenantId(org.Key);
            var row = await context.Tenants.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
            if (row is null)
            {
                row = new Tenant { Id = id };
                context.Tenants.Add(row);
            }

            row.Name = org.Name;
            row.LegalName = org.LegalName;
            row.Cnpj = org.Cnpj;
            row.Slug = org.Slug;
            row.CreatedAt = org.CreatedAt;
            row.Status = org.SuspendedAt is null ? TenantStatus.Active : TenantStatus.Suspended;
            row.SuspendedAt = org.SuspendedAt;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedUnitsAsync(IServiceProvider services, SeedOrg org, CancellationToken cancellationToken)
    {
        var tenantId = TenantId(org.Key);
        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var context = scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>();
        for (var index = 0; index < org.Units.Length; index++)
        {
            var seed = org.Units[index];
            var unitId = UnitId(org.Key, index + 1);
            var row = await context.Units.FirstOrDefaultAsync(u => u.Id == unitId, cancellationToken);
            if (row is null)
            {
                row = new Unit { Id = unitId, TenantId = tenantId, CreatedAt = org.CreatedAt };
                context.Units.Add(row);
            }

            row.Name = seed.Name;
            row.Cep = seed.Cep;
            row.Street = seed.Street;
            row.Number = seed.Number;
            row.District = seed.District;
            row.City = seed.City;
            row.State = seed.State;
            row.TimeZone = "America/Sao_Paulo";
            row.Specialty = "dentistry";
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedUsersAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        foreach (var member in Orgs.SelectMany(org => org.Team).DistinctBy(m => m.Key))
        {
            var id = UserId(member.Key);
            if (await manager.FindByIdAsync(id.ToString()) is not null)
            {
                continue;
            }

            var email = EmailOf(member);
            var user = new AppUser
            {
                Id = id,
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = member.FullName,
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            };
            var result = await manager.CreateAsync(user, IdentitySeeder.DefaultPassword);
            if (!result.Succeeded)
            {
                // Error codes only: descriptions could echo input.
                throw new InvalidOperationException($"Seeding user {email} failed: {string.Join(", ", result.Errors.Select(e => e.Code))}.");
            }
        }
    }

    private static async Task SeedMembershipsAsync(IServiceProvider services, SeedOrg org, CancellationToken cancellationToken)
    {
        var tenantId = TenantId(org.Key);
        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var context = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        foreach (var member in org.Team)
        {
            var userId = UserId(member.Key);
            var unitId = UnitId(org.Key, member.Unit);
            var exists = await context.UnitMemberships.AnyAsync(
                m => m.TenantId == tenantId && m.UnitId == unitId && m.UserId == userId && m.Role == member.Role,
                cancellationToken);
            if (!exists)
            {
                context.UnitMemberships.Add(new UnitMembership
                {
                    Id = DeterministicGuid.Create($"platform:membership:{member.Key}:{org.Key}:{member.Unit}:{member.Role}"),
                    TenantId = tenantId,
                    UnitId = unitId,
                    UserId = userId,
                    Role = member.Role,
                    CreatedAt = org.CreatedAt,
                });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
