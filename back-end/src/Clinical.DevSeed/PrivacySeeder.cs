using Clinical.Patients;
using Clinical.Patients.Persistence;
using Clinical.Patients.Privacy;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>
/// Links <c>paciente@</c> to the patient <c>adult1</c> of organization 1 (same e-mail), with the current terms and policy accepted
/// and one open correction request. Dev only; ids are stable across runs.
/// </summary>
public sealed class PrivacySeeder : IDevSeeder
{
    private static readonly DateTimeOffset SeedMoment = new(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);

    public string Name => "privacy";

    public int Order => 800;

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var tenantId = OrganizationsSeeder.TenantId(1);
        var account = IdentitySeeder.UserId("paciente");
        var patientId = PatientsSeeder.PatientId(1, "adult1");

        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var context = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();

        var patient = await context.Patients.FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            ?? throw new InvalidOperationException("Run the patients seed first.");
        patient.Email = IdentitySeeder.EmailOf("paciente");
        patient.UserId = account;

        foreach (var document in new[] { Consent.Terms, Consent.PrivacyPolicy })
        {
            var id = DeterministicGuid.Create($"privacy:tenant:1:consent:{document}");
            if (!await context.Consents.AnyAsync(c => c.Id == id, cancellationToken))
            {
                context.Consents.Add(new Consent
                {
                    Id = id,
                    TenantId = tenantId,
                    PatientId = patientId,
                    Document = document,
                    Version = "1",
                    Purpose = document == Consent.Terms ? "platform_use" : "health_data_processing",
                    LegalBasis = document == Consent.Terms ? "contract_execution" : "consent",
                    AcceptedAt = SeedMoment,
                    Channel = Consent.ChannelApp,
                    RecordedBy = account,
                });
            }
        }

        var requestId = DeterministicGuid.Create("privacy:tenant:1:request:correction");
        if (!await context.DataSubjectRequests.AnyAsync(r => r.Id == requestId, cancellationToken))
        {
            context.DataSubjectRequests.Add(new DataSubjectRequest
            {
                Id = requestId,
                TenantId = tenantId,
                PatientId = patientId,
                Type = DataSubjectRequest.Correction,
                Status = DataSubjectRequest.Open,
                Details = "Meu celular mudou. Favor atualizar o cadastro.",
                OpenedAt = SeedMoment,
                OpenedBy = account,
                DueAt = SeedMoment.AddDays(DataSubjectRequest.DeadlineDays),
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
