using Clinical.Identity.Contracts;
using Npgsql;

namespace Clinical.IntegrationTests.Support;

/// <summary>Arranges Identity rows with the superuser connection (bypasses RLS) so tests can attack as <c>clinical_app</c>.</summary>
public static class IdentityTestData
{
    public static async Task InsertUserAsync(TenantDatabaseFixture database, Guid userId, string? email = null)
    {
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.SuperuserConnectionString);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO identity.users (id, user_name, normalized_user_name, email, normalized_email, email_confirmed,
                phone_number_confirmed, two_factor_enabled, lockout_enabled, access_failed_count, full_name, is_platform_admin, created_at)
            VALUES (@id, @email, upper(@email), @email, upper(@email), true, false, false, true, 0, 'Test User', false, now())
            """,
            connection);
        command.Parameters.AddWithValue("id", userId);
        command.Parameters.AddWithValue("email", email ?? $"{userId}@example.test");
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
    }
}
