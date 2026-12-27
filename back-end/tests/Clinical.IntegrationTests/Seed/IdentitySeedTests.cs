using Clinical.DevSeed;
using Clinical.Identity.Persistence;
using Clinical.IntegrationTests.Support;
using Microsoft.AspNetCore.Identity;

namespace Clinical.IntegrationTests.Seed;

public sealed class IdentitySeedTests(SeedDatabaseFixture database) : IClassFixture<SeedDatabaseFixture>
{
    private static readonly string[] ExpectedMemberships =
    [
        "admin|admin|1|1", "admin|admin|1|2", "admin2|admin|2|1", "clinico|clinician|1|1",
        "clinico.inativo|clinician|1|1", "clinico.pendente|clinician|1|1",
        "multiorg|secretary|1|1", "multiorg|secretary|2|1", "multipapel|admin|1|2", "multipapel|clinician|1|1",
        "secretaria|secretary|1|1",
    ];

    private const string MembershipSql =
        """
        SELECT split_part(u.email, '@', 1) || '|' || m.role || '|' || (CASE WHEN m.tenant_id = @t1 THEN '1' ELSE '2' END)
            || '|' || (CASE WHEN m.unit_id IN (@u11, @u21) THEN '1' ELSE '2' END)
        FROM identity.unit_memberships m JOIN identity.users u ON u.id = m.user_id WHERE u.email LIKE '%@test.com' ORDER BY 1
        """;

    [Fact]
    public async Task Seed_creates_one_user_per_role_and_the_multi_cases_idempotently()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var first = (await database.QueryAsync<string>("SELECT id || '|' || email FROM identity.users WHERE email LIKE '%@test.com'")).Order(StringComparer.Ordinal).ToList();
        var firstMemberships = await MembershipsAsync();

        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var second = (await database.QueryAsync<string>("SELECT id || '|' || email FROM identity.users WHERE email LIKE '%@test.com'")).Order(StringComparer.Ordinal).ToList();
        var secondMemberships = await MembershipsAsync();

        Assert.Equal(10, first.Count);
        Assert.Equal(first, second);
        Assert.Equal(ExpectedMemberships.Order(StringComparer.Ordinal), firstMemberships);
        Assert.Equal(firstMemberships, secondMemberships);
    }

    [Fact]
    public async Task Seed_gives_clinicians_a_registry_in_each_state_idempotently()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var rows = await database.QueryAsync<string>(
            "SELECT split_part(u.email, '@', 1) || '|' || r.council || '-' || r.uf || ' ' || r.number || '|' || r.status FROM identity.professional_registries r JOIN identity.users u ON u.id = r.user_id ORDER BY 1");

        Assert.Equal(
            [
                "clinico.inativo|CRO-SP 45678|inactive",
                "clinico.pendente|CRO-ES 34567|pending",
                "clinico|CRO-ES 12345|active",
                "multipapel|CRO-ES 23456|active",
            ],
            rows.Order(StringComparer.Ordinal).ToList());
    }

    [Fact]
    public async Task Seed_creates_two_pending_invitations_for_organization_1_idempotently_with_usable_tokens()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var rows = await database.QueryAsync<string>(
            "SELECT email || '|' || role || '|' || status || '|' || token_hash FROM identity.invitations WHERE email LIKE '%@example.com' ORDER BY email");

        Assert.Equal(
            [
                $"joana.martins@example.com|secretary|pending|{Clinical.Identity.Invitations.InvitationTokens.Hash(InvitationsSeeder.TokenOf("joana"))}",
                $"ricardo.almeida@example.com|clinician|pending|{Clinical.Identity.Invitations.InvitationTokens.Hash(InvitationsSeeder.TokenOf("ricardo"))}",
            ],
            rows);
    }

    [Fact]
    public async Task Seed_marks_only_the_super_admin_and_leaves_patient_without_membership()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var platform = await database.QueryAsync<string>("SELECT email FROM identity.users WHERE is_platform_admin");
        var withoutMembership = await database.QueryAsync<string>(
            "SELECT email FROM identity.users u WHERE NOT EXISTS (SELECT 1 FROM identity.unit_memberships m WHERE m.user_id = u.id) ORDER BY email");

        Assert.Equal([IdentitySeeder.EmailOf("superadmin")], platform);
        Assert.Equal([IdentitySeeder.EmailOf("paciente"), IdentitySeeder.EmailOf("superadmin")], withoutMembership);
    }

    [Fact]
    public async Task Seeded_password_verifies_against_the_stored_hash()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var hashes = await database.QueryAsync<string>("SELECT password_hash FROM identity.users");

        var hasher = new PasswordHasher<AppUser>();
        Assert.All(hashes, hash =>
            Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(new AppUser(), hash, IdentitySeeder.DefaultPassword)));
        Assert.All(hashes, hash => Assert.DoesNotContain(IdentitySeeder.DefaultPassword, hash, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Seed_resets_users_created_with_an_older_password()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var oldHash = new PasswordHasher<AppUser>().HashPassword(new AppUser(), "Old-Password-1");
        var email = IdentitySeeder.EmailOf("secretaria");
        await database.QueryAsync<string>(
            $"UPDATE identity.users SET password_hash = '{oldHash}' WHERE email = '{email}' RETURNING email");

        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var hash = Assert.Single(await database.QueryAsync<string>($"SELECT password_hash FROM identity.users WHERE email = '{email}'"));
        Assert.NotEqual(
            PasswordVerificationResult.Failed,
            new PasswordHasher<AppUser>().VerifyHashedPassword(new AppUser(), hash, IdentitySeeder.DefaultPassword));
    }

    [Fact]
    public async Task Seed_renames_users_seeded_with_an_older_email_domain()
    {
        Assert.Equal(0, await database.RunSeedAsync("Development"));
        var id = IdentitySeeder.UserId("clinico");
        await database.QueryAsync<string>(
            $"UPDATE identity.users SET email = 'clinico@old.test', normalized_email = 'CLINICO@OLD.TEST', user_name = 'clinico@old.test', normalized_user_name = 'CLINICO@OLD.TEST' WHERE id = '{id}' RETURNING email");

        Assert.Equal(0, await database.RunSeedAsync("Development"));

        var emails = await database.QueryAsync<string>($"SELECT email || '|' || user_name FROM identity.users WHERE id = '{id}'");
        Assert.Equal([$"{IdentitySeeder.EmailOf("clinico")}|{IdentitySeeder.EmailOf("clinico")}"], emails);
        Assert.Equal(10, (await database.QueryAsync<string>("SELECT email FROM identity.users WHERE email LIKE '%@test.com'")).Count);
    }

    private async Task<List<string>> MembershipsAsync()
    {
        var sql = MembershipSql
            .Replace("@t1", $"'{OrganizationsSeeder.TenantId(1)}'", StringComparison.Ordinal)
            .Replace("@u11", $"'{OrganizationsSeeder.UnitId(1, 1)}'", StringComparison.Ordinal)
            .Replace("@u21", $"'{OrganizationsSeeder.UnitId(2, 1)}'", StringComparison.Ordinal);
        return [.. (await database.QueryAsync<string>(sql)).Order(StringComparer.Ordinal)];
    }
}
