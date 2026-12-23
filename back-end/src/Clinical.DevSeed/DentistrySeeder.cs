using Clinical.Dentistry;
using Clinical.Dentistry.Persistence;
using Clinical.Dentistry.Procedures;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>Default procedure catalog in every seeded unit and the odontogram of the seeded patient <c>adult1</c> of organization 1. Ids are stable across runs.</summary>
public sealed class DentistrySeeder : IDevSeeder
{
    private static readonly DateTimeOffset SeedMoment = new(2026, 1, 5, 12, 30, 0, TimeSpan.Zero);

    private const int TenantCount = 2;
    private const int UnitsPerTenant = 2;

    public static Guid ProcedureId(int tenantIndex, int unitIndex, string code) =>
        DeterministicGuid.Create($"dentistry:tenant:{tenantIndex}:unit:{unitIndex}:procedure:{code}");

    public static Guid EntryId(string key) => DeterministicGuid.Create($"dentistry:tenant:1:entry:{key}");

    public string Name => "dentistry";

    public int Order => 700;

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        for (var tenantIndex = 1; tenantIndex <= TenantCount; tenantIndex++)
        {
            await using var scope = services.CreateAsyncScope();
            var tenantId = OrganizationsSeeder.TenantId(tenantIndex);
            scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
            var context = scope.ServiceProvider.GetRequiredService<DentistryDbContext>();

            await SeedCatalogAsync(context, tenantIndex, tenantId, cancellationToken);
            if (tenantIndex == 1)
            {
                await SeedOdontogramAsync(context, tenantId, cancellationToken);
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedCatalogAsync(DentistryDbContext context, int tenantIndex, Guid tenantId, CancellationToken cancellationToken)
    {
        for (var unitIndex = 1; unitIndex <= UnitsPerTenant; unitIndex++)
        {
            var unitId = OrganizationsSeeder.UnitId(tenantIndex, unitIndex);
            var existing = await context.Procedures.Where(p => p.UnitId == unitId).Select(p => p.Code).ToListAsync(cancellationToken);
            foreach (var item in DefaultProcedureCatalog.Items.Where(item => !existing.Contains(item.Code)))
            {
                context.Procedures.Add(new Procedure
                {
                    Id = ProcedureId(tenantIndex, unitIndex, item.Code),
                    TenantId = tenantId,
                    UnitId = unitId,
                    Code = item.Code,
                    Name = item.Name,
                    DefaultPrice = item.DefaultPrice,
                    CreatedAt = SeedMoment,
                });
            }
        }
    }

    private static async Task SeedOdontogramAsync(DentistryDbContext context, Guid tenantId, CancellationToken cancellationToken)
    {
        // Append-only ledger: seed once, never update.
        if (await context.OdontogramEntries.AnyAsync(entry => entry.Id == EntryId("caries-36"), cancellationToken))
        {
            return;
        }

        var unitId = OrganizationsSeeder.UnitId(1, 1);
        var patientId = PatientsSeeder.PatientId(1, "adult1");
        var clinician = IdentitySeeder.UserId("clinico");
        context.OdontogramEntries.AddRange(
            Condition("caries-36", 36, ["O"], "caries", 1, 0),
            Condition("missing-18", 18, [], "missing", 2, 10));

        OdontogramEntry Condition(string key, short tooth, string[] faces, string code, int evolution, int minutes) => new()
        {
            Id = EntryId(key),
            TenantId = tenantId,
            UnitId = unitId,
            PatientId = patientId,
            Tooth = tooth,
            Faces = faces,
            Kind = EntryKinds.Condition,
            Code = code,
            EvolutionId = MedicalRecordsSeeder.EvolutionId(evolution),
            AuthorId = clinician,
            RecordedAt = SeedMoment.AddMinutes(minutes),
        };
    }
}
