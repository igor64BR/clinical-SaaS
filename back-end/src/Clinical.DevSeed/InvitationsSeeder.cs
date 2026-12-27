using System.Security.Cryptography;
using System.Text;
using Clinical.Identity.Contracts;
using Clinical.Identity.Invitations;
using Clinical.Identity.Persistence;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinical.DevSeed;

/// <summary>
/// Two pending team invitations in organization 1, sent by <c>admin@test.com</c>. Fake people. Tokens are fixed so the accept
/// screen can be tried by hand (see <see cref="TokenOf"/>); never reuse this scheme outside dev.
/// </summary>
public sealed class InvitationsSeeder : IDevSeeder
{
    private sealed record SeedInvitation(string Key, string Email, TeamRole Role, int Unit);

    private static readonly SeedInvitation[] Invitations =
    [
        new("joana", "joana.martins@example.com", TeamRole.Secretary, 1),
        new("ricardo", "ricardo.almeida@example.com", TeamRole.Clinician, 2),
    ];

    public string Name => "invitations";

    public int Order => 250;

    public static Guid InvitationId(string key) => DeterministicGuid.Create($"identity:invitation:{key}");

    /// <summary>Token of the seeded invitation, to open <c>/aceitar-convite?token=...</c> in dev.</summary>
    public static string TokenOf(string key) =>
        InvitationTokens.Build(OrganizationsSeeder.TenantId(1), SHA256.HashData(Encoding.UTF8.GetBytes($"dev-invitation:{key}")));

    public async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var tenantId = OrganizationsSeeder.TenantId(1);
        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().TenantId = tenantId;
        var context = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var now = DateTimeOffset.UtcNow;
        foreach (var seed in Invitations)
        {
            var id = InvitationId(seed.Key);
            if (await context.Invitations.AnyAsync(i => i.Id == id, cancellationToken))
            {
                continue;
            }

            context.Invitations.Add(new Invitation
            {
                Id = id,
                TenantId = tenantId,
                UnitId = OrganizationsSeeder.UnitId(1, seed.Unit),
                Email = seed.Email,
                Role = seed.Role,
                TokenHash = InvitationTokens.Hash(TokenOf(seed.Key)),
                Status = InvitationStatus.Pending,
                ExpiresAt = now.AddDays(Invitation.ValidDays),
                InvitedBy = IdentitySeeder.UserId("admin"),
                CreatedAt = now,
                UpdatedAt = now,
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
