using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Microsoft.AspNetCore.Identity;
using Npgsql;

namespace Clinical.IntegrationTests.Support;

/// <summary>Arranges Identity rows with the superuser connection (bypasses RLS) so tests can attack as <c>clinical_app</c>.</summary>
public static class IdentityTestData
{
    public const string Password = "Correct-horse-1";

    public static async Task<string> InsertUserAsync(
        TenantDatabaseFixture database,
        Guid userId,
        string? email = null,
        bool isPlatformAdmin = false,
        string password = Password)
    {
        email ??= $"{userId}@example.test";
        var hash = new PasswordHasher<AppUser>().HashPassword(new AppUser(), password);
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO identity.users (id, user_name, normalized_user_name, email, normalized_email, email_confirmed, password_hash, security_stamp, concurrency_stamp,
                phone_number_confirmed, two_factor_enabled, lockout_enabled, access_failed_count, full_name, is_platform_admin, created_at)
            VALUES (@id, @email, upper(@email), @email, upper(@email), true, @hash, gen_random_uuid()::text, gen_random_uuid()::text, false, false, true, 0, 'Test User', @admin, now())
            """,
            connection);
        command.Parameters.AddWithValue("id", userId);
        command.Parameters.AddWithValue("email", email);
        command.Parameters.AddWithValue("hash", hash);
        command.Parameters.AddWithValue("admin", isPlatformAdmin);
        await command.ExecuteNonQueryAsync();
        return email;
    }

    public static async Task<Guid> InsertUnitAsync(TenantDatabaseFixture database, Guid tenantId, string name, bool isActive = true)
    {
        var id = Guid.NewGuid();
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(
            "INSERT INTO organizations.units (id, tenant_id, name, is_active, created_at) VALUES (@id, @tenant, @name, @active, now())",
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("tenant", tenantId);
        command.Parameters.AddWithValue("name", name);
        command.Parameters.AddWithValue("active", isActive);
        await command.ExecuteNonQueryAsync();
        return id;
    }

    public static async Task DeleteMembershipsAsync(TenantDatabaseFixture database, Guid userId)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand("DELETE FROM identity.unit_memberships WHERE user_id = @id", connection);
        command.Parameters.AddWithValue("id", userId);
        await command.ExecuteNonQueryAsync();
    }

    public static async Task InsertMembershipAsync(
        TenantDatabaseFixture database,
        Guid tenantId,
        Guid unitId,
        Guid userId,
        TeamRole role)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(
            "INSERT INTO identity.unit_memberships (id, tenant_id, unit_id, user_id, role, created_at) VALUES (gen_random_uuid(), @tenant, @unit, @user, @role, now())",
            connection);
        command.Parameters.AddWithValue("tenant", tenantId);
        command.Parameters.AddWithValue("unit", unitId);
        command.Parameters.AddWithValue("user", userId);
        command.Parameters.AddWithValue("role", role.ToString().ToLowerInvariant());
        await command.ExecuteNonQueryAsync();

        // RN-22: a clinician writes clinical data only with an active registry, so test clinicians get one by default.
        if (role == TeamRole.Clinician)
        {
            await SetRegistryAsync(database, tenantId, userId, RegistryStatus.Active);
        }
    }

    /// <summary>Upserts the professional registry of a user (bypasses RLS) with a realistic CRO and the given status.</summary>
    public static async Task SetRegistryAsync(TenantDatabaseFixture database, Guid tenantId, Guid userId, string status)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO identity.professional_registries (id, tenant_id, user_id, council, number, uf, status, validated_by, validated_at, created_at, updated_at)
            VALUES (gen_random_uuid(), @tenant, @user, 'CRO', '12345', 'ES', @status, NULL, CASE WHEN @status = 'active' THEN now() END, now(), now())
            ON CONFLICT (tenant_id, user_id) DO UPDATE SET status = @status, updated_at = now()
            """,
            connection);
        command.Parameters.AddWithValue("tenant", tenantId);
        command.Parameters.AddWithValue("user", userId);
        command.Parameters.AddWithValue("status", status);
        await command.ExecuteNonQueryAsync();
    }
}
