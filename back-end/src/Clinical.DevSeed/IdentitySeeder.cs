using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>
/// One user per role plus the multi-role and multi-org cases, on top of the organizations seed.
/// Dev only. The shared password is documented in the seed README and never written to logs.
/// </summary>
public sealed class IdentitySeeder : IDevSeeder
{
    public const string DefaultPassword = "Password@123";

    private sealed record SeedUser(string Key, string FullName, bool IsPlatformAdmin, (int Tenant, int Unit, TeamRole Role)[] Memberships);

    private static readonly SeedUser[] Users =
    [
        new("paciente", "Paciente Dev", false, []),
        new("secretaria", "Secretaria Dev", false, [(1, 1, TeamRole.Secretary)]),
        new("clinico", "Dra. Camila Rocha", false, [(1, 1, TeamRole.Clinician)]),
        new("admin", "Admin Dev", false, [(1, 1, TeamRole.Admin), (1, 2, TeamRole.Admin)]),
        new("admin2", "Admin Org 2 Dev", false, [(2, 1, TeamRole.Admin)]),
        new("superadmin", "Super Admin Dev", true, []),
        new("multipapel", "Multi Papel Dev", false, [(1, 1, TeamRole.Clinician), (1, 2, TeamRole.Admin)]),
        new("clinico.pendente", "Dr. Rafael Lima", false, [(1, 1, TeamRole.Clinician)]),
        new("clinico.inativo", "Dra. Helena Souza", false, [(1, 1, TeamRole.Clinician)]),
        new("multiorg", "Multi Org Dev", false, [(1, 1, TeamRole.Secretary), (2, 1, TeamRole.Secretary)]),
    ];

    /// <summary>RF-IAM-14 demo: realistic CRO and the state of each seed clinician. Others keep no registry.</summary>
    private static readonly Dictionary<string, (string Number, string Uf, string Status)> Registries = new()
    {
        ["clinico"] = ("12345", "ES", RegistryStatus.Active),
        ["multipapel"] = ("23456", "ES", RegistryStatus.Active),
        ["clinico.pendente"] = ("34567", "ES", RegistryStatus.Pending),
        ["clinico.inativo"] = ("45678", "SP", RegistryStatus.Inactive),
    };

    public string Name => "identity";

    public int Order => 200;

    public static string EmailOf(string key) => $"{key}@test.com";

    public static Guid UserId(string key) => DeterministicGuid.Create($"identity:user:{key}");

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        await using (var scope = services.CreateAsyncScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            foreach (var seed in Users)
            {
                await EnsureUserAsync(manager, seed);
            }
        }

        foreach (var tenantIndex in Users.SelectMany(u => u.Memberships).Select(m => m.Tenant).Distinct())
        {
            // RLS applies to the owner role too, so memberships are written inside each tenant.
            var tenantId = OrganizationsSeeder.TenantId(tenantIndex);
            await using var scope = services.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
            var context = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            foreach (var seed in Users)
            {
                foreach (var (tenant, unit, role) in seed.Memberships.Where(m => m.Tenant == tenantIndex))
                {
                    var userId = UserId(seed.Key);
                    var unitId = OrganizationsSeeder.UnitId(tenant, unit);
                    var exists = await context.UnitMemberships.AnyAsync(
                        m => m.TenantId == tenantId && m.UnitId == unitId && m.UserId == userId && m.Role == role,
                        cancellationToken);
                    if (!exists)
                    {
                        context.UnitMemberships.Add(new UnitMembership
                        {
                            Id = DeterministicGuid.Create($"identity:membership:{seed.Key}:{tenant}:{unit}:{role}"),
                            TenantId = tenantId,
                            UnitId = unitId,
                            UserId = userId,
                            Role = role,
                            CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                        });
                    }
                }
            }

            await context.SaveChangesAsync(cancellationToken);
            await EnsureRegistriesAsync(context, tenantId, tenantIndex, cancellationToken);
        }
    }

    private static async Task EnsureRegistriesAsync(IdentityDbContext context, Guid tenantId, int tenantIndex, CancellationToken cancellationToken)
    {
        var admin = UserId("admin");
        var moment = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        foreach (var (key, (number, uf, status)) in Registries)
        {
            var seed = Users.Single(u => u.Key == key);
            var userId = UserId(key);
            if (!seed.Memberships.Any(m => m.Tenant == tenantIndex) || await context.ProfessionalRegistries.AnyAsync(r => r.TenantId == tenantId && r.UserId == userId, cancellationToken))
            {
                continue;
            }

            context.ProfessionalRegistries.Add(new ProfessionalRegistry
            {
                Id = DeterministicGuid.Create($"identity:registry:{key}:{tenantIndex}"),
                TenantId = tenantId,
                UserId = userId,
                Number = number,
                Uf = uf,
                Status = status,
                ValidatedBy = status == RegistryStatus.Pending ? null : admin,
                ValidatedAt = status == RegistryStatus.Pending ? null : moment,
                InactivatedBy = status == RegistryStatus.Inactive ? admin : null,
                InactivatedAt = status == RegistryStatus.Inactive ? moment.AddDays(30) : null,
                CreatedAt = moment,
                UpdatedAt = moment,
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureUserAsync(UserManager<AppUser> manager, SeedUser seed)
    {
        var email = EmailOf(seed.Key);
        if (await manager.FindByIdAsync(UserId(seed.Key).ToString()) is { } existing)
        {
            if (existing.Email != email)
            {
                // Seed users are keyed by id, so a domain change renames them instead of duplicating.
                Ensure(await manager.SetEmailAsync(existing, email), email);
                Ensure(await manager.SetUserNameAsync(existing, email), email);
                existing.EmailConfirmed = true;
                Ensure(await manager.UpdateAsync(existing), email);
            }

            if (existing.FullName != seed.FullName || existing.IsPlatformAdmin != seed.IsPlatformAdmin)
            {
                existing.FullName = seed.FullName;
                existing.IsPlatformAdmin = seed.IsPlatformAdmin;
                Ensure(await manager.UpdateAsync(existing), email);
            }

            // Keeps databases seeded before a password change in sync with DefaultPassword.
            if (!await manager.CheckPasswordAsync(existing, DefaultPassword))
            {
                Ensure(await manager.RemovePasswordAsync(existing), email);
                Ensure(await manager.AddPasswordAsync(existing, DefaultPassword), email);
            }

            return;
        }

        var user = new AppUser
        {
            Id = UserId(seed.Key),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = seed.FullName,
            IsPlatformAdmin = seed.IsPlatformAdmin,
            CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        };
        Ensure(await manager.CreateAsync(user, DefaultPassword), email);
    }

    private static void Ensure(IdentityResult result, string email)
    {
        if (!result.Succeeded)
        {
            // Error codes only: descriptions could echo input.
            throw new InvalidOperationException($"Seeding user {email} failed: {string.Join(", ", result.Errors.Select(e => e.Code))}.");
        }
    }
}
