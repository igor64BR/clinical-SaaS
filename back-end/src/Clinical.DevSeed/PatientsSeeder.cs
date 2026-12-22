using System.Globalization;
using Bogus;
using Clinical.Patients;
using Clinical.Patients.Persistence;
using Clinical.Patients.Security;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>Patients of both organizations, including a minor with a guardian. Fake data only; ids are stable across runs.</summary>
public sealed class PatientsSeeder : IDevSeeder
{
    private const int RandomSeed = 20260102;
    private const int AdultsPerTenant = 4;
    private static readonly DateTimeOffset SeedMoment = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static Guid PatientId(int tenantIndex, string key) => DeterministicGuid.Create($"patients:tenant:{tenantIndex}:patient:{key}");

    public string Name => "patients";

    public int Order => 300;

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var faker = new Faker("pt_BR") { Random = new Randomizer(RandomSeed) };
        var protector = services.GetRequiredService<IFieldProtector>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        for (var tenantIndex = 1; tenantIndex <= 2; tenantIndex++)
        {
            var tenantId = OrganizationsSeeder.TenantId(tenantIndex);
            var admin = IdentitySeeder.UserId(tenantIndex == 1 ? "admin" : "admin2");
            var unitId = OrganizationsSeeder.UnitId(tenantIndex, 1);

            await using var scope = services.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
            var context = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();

            Patient Build(string key, int cpfBase, DateOnly birth)
            {
                var name = faker.Name.FullName();
                var cpf = CpfFrom(tenantIndex * 100_000_000 + cpfBase);
                var mobile = $"+55119{faker.Random.Number(10_000_000, 99_999_999).ToString(CultureInfo.InvariantCulture)}";
                return new Patient
                {
                    Id = PatientId(tenantIndex, key),
                    TenantId = tenantId,
                    FullName = name,
                    SearchName = PatientIdentifiers.NormalizeName(name),
                    CpfCipher = protector.Protect(tenantId, cpf),
                    CpfIndex = protector.BlindIndex(tenantId, "cpf", cpf),
                    BirthDate = birth,
                    Email = $"{key}.t{tenantIndex}@clinical.test",
                    MobileCipher = protector.Protect(tenantId, mobile),
                    MobileIndex = protector.BlindIndex(tenantId, "mobile", mobile),
                    OriginUnitId = unitId,
                    CreatedAt = SeedMoment,
                    CreatedBy = admin,
                };
            }

            var plan = Enumerable.Range(1, AdultsPerTenant)
                .Select(i => ($"adult{i}", i, new DateOnly(1970 + (i * 7), i, 10 + i)))
                .ToList();
            var minorBirth = today.AddYears(-9);
            foreach (var (key, cpfBase, birth) in plan)
            {
                if (!await context.Patients.AnyAsync(p => p.Id == PatientId(tenantIndex, key), cancellationToken))
                {
                    context.Patients.Add(Build(key, cpfBase, birth));
                }
            }

            var minorId = PatientId(tenantIndex, "minor");
            if (!await context.Patients.AnyAsync(p => p.Id == minorId, cancellationToken))
            {
                context.Patients.Add(Build("minor", 50, minorBirth));
                context.Guardianships.Add(new Guardianship
                {
                    Id = DeterministicGuid.Create($"patients:tenant:{tenantIndex}:guardianship:minor"),
                    TenantId = tenantId,
                    PatientId = minorId,
                    GuardianPatientId = PatientId(tenantIndex, "adult1"),
                    Status = tenantIndex == 1 ? Guardianship.PendingDocument : Guardianship.Verified,
                    VerifiedBy = tenantIndex == 1 ? null : admin,
                    VerifiedAt = tenantIndex == 1 ? null : SeedMoment,
                    CreatedAt = SeedMoment,
                });
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>Valid CPF (correct check digits) from a 9 digit number. Fake data.</summary>
    private static string CpfFrom(int number)
    {
        var digits = number.ToString(CultureInfo.InvariantCulture).PadLeft(9, '1')[..9].Select(c => c - '0').ToList();
        digits.Add(CheckDigit(digits));
        digits.Add(CheckDigit(digits));
        return string.Concat(digits);
    }

    private static int CheckDigit(List<int> digits)
    {
        var sum = digits.Select((d, i) => d * (digits.Count + 1 - i)).Sum();
        var rest = sum * 10 % 11;
        return rest == 10 ? 0 : rest;
    }
}
