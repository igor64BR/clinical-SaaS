using Clinical.Notifications;
using Clinical.Notifications.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>A few in-app notifications for <c>paciente@</c> in organization 1. Fake text, no clinical data; ids are stable across runs.</summary>
public sealed class NotificationsSeeder : IDevSeeder
{
    private static readonly DateTimeOffset SeedMoment = new(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);

    public static Guid NotificationId(string key) => DeterministicGuid.Create($"notifications:tenant:1:notification:{key}");

    public string Name => "notifications";

    public int Order => 700;

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var tenantId = OrganizationsSeeder.TenantId(1);
        var patientAccount = IdentitySeeder.UserId("paciente");

        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var context = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();

        var samples = new (string Key, string Type, string Title, string Body, int AgeMinutes, bool Read)[]
        {
            ("created", "appointment.created", "Consulta agendada", "Sua consulta foi agendada para 12/01/2026 às 09:00.", 180, true),
            ("reminder", "appointment.reminder_24h", "Lembrete de consulta", "Lembrando que sua consulta é amanhã, 12/01/2026 às 09:00.", 60, false),
            ("receipt", "payment.receipt", "Pagamento recebido", "Recebemos seu pagamento de R$ 100,00 (dinheiro).", 10, false),
        };

        foreach (var sample in samples)
        {
            var id = NotificationId(sample.Key);
            if (await context.UserNotifications.AnyAsync(entry => entry.Id == id, cancellationToken))
            {
                continue;
            }

            var createdAt = SeedMoment.AddMinutes(-sample.AgeMinutes);
            context.UserNotifications.Add(new UserNotification
            {
                Id = id,
                TenantId = tenantId,
                UserId = patientAccount,
                Type = sample.Type,
                Title = sample.Title,
                Body = sample.Body,
                CreatedAt = createdAt,
                ReadAt = sample.Read ? createdAt.AddMinutes(5) : null,
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
