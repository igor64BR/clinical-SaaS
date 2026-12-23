using Clinical.MedicalRecords;
using Clinical.MedicalRecords.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>Medical record of the seeded patient <c>adult1</c> of organization 1: anamnesis v1 and two evolutions. Fake content; ids are stable across runs.</summary>
public sealed class MedicalRecordsSeeder : IDevSeeder
{
    private static readonly DateTimeOffset SeedMoment = new(2026, 1, 5, 12, 30, 0, TimeSpan.Zero);

    public static Guid RecordId { get; } = DeterministicGuid.Create("medical-records:tenant:1:record:adult1");

    public static Guid EvolutionId(int index) => DeterministicGuid.Create($"medical-records:tenant:1:evolution:{index}");

    public string Name => "medical-records";

    public int Order => 600;

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var tenantId = OrganizationsSeeder.TenantId(1);
        var unitId = OrganizationsSeeder.UnitId(1, 1);
        var clinician = IdentitySeeder.UserId("clinico");

        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var context = scope.ServiceProvider.GetRequiredService<MedicalRecordsDbContext>();

        // Append-only tables: seed once, never update.
        if (await context.MedicalRecords.AnyAsync(record => record.Id == RecordId, cancellationToken))
        {
            return;
        }

        context.MedicalRecords.Add(new MedicalRecord
        {
            Id = RecordId,
            TenantId = tenantId,
            PatientId = PatientsSeeder.PatientId(1, "adult1"),
            UnitId = unitId,
            CreatedBy = clinician,
            CreatedAt = SeedMoment,
        });
        context.AnamnesisVersions.Add(new AnamnesisVersion
        {
            Id = DeterministicGuid.Create("medical-records:tenant:1:anamnesis:1"),
            TenantId = tenantId,
            MedicalRecordId = RecordId,
            Version = 1,
            TemplateSpecialty = "dentistry",
            TemplateVersion = "provisional-1",
            Answers = """{"chief-complaint":"Dor ao mastigar","allergies":"Penicilina","uses-anticoagulant":false,"smoker":false}""",
            AuthorUserId = clinician,
            UnitId = unitId,
            CreatedAt = SeedMoment,
        });
        context.Evolutions.AddRange(
            new Evolution
            {
                Id = EvolutionId(1),
                TenantId = tenantId,
                MedicalRecordId = RecordId,
                Text = "Avaliação inicial. Cárie no dente 36, indicada restauração.",
                AppointmentId = SchedulingSeeder.AppointmentId,
                AuthorUserId = clinician,
                UnitId = unitId,
                CreatedAt = SeedMoment,
            },
            new Evolution
            {
                Id = EvolutionId(2),
                TenantId = tenantId,
                MedicalRecordId = RecordId,
                Text = "Orientada higiene e retorno em 15 dias.",
                AuthorUserId = clinician,
                UnitId = unitId,
                CreatedAt = SeedMoment.AddMinutes(10),
            });
        await context.SaveChangesAsync(cancellationToken);
    }
}
