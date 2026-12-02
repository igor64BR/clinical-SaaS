using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;
using Npgsql;

namespace Clinical.IntegrationTests.Identity;

public sealed class MembershipRlsTests(TenantDatabaseFixture database) : IClassFixture<TenantDatabaseFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Own_memberships_are_visible_across_tenants_without_a_tenant()
    {
        var user = await ArrangeUserWithMembershipsInBothTenantsAsync();
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await SetAsync(connection, user: user);

        var tenants = await TenantsOfMembershipsAsync(connection);

        Assert.Equal([TenantDatabaseFixture.TenantA, TenantDatabaseFixture.TenantB], tenants.Order());
    }

    [Fact]
    public async Task Memberships_of_other_users_stay_hidden_without_a_tenant()
    {
        var user = await ArrangeUserWithMembershipsInBothTenantsAsync();
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await SetAsync(connection, user: Guid.NewGuid());

        Assert.Empty(await TenantsOfMembershipsAsync(connection));
        Assert.NotEqual(Guid.Empty, user);
    }

    [Fact]
    public async Task Self_policy_does_not_reveal_other_tenant_rows_of_other_users()
    {
        var owner = await ArrangeUserWithMembershipsInBothTenantsAsync();
        var other = Guid.NewGuid();
        await IdentityTestData.InsertUserAsync(database, other);
        await IdentityTestData.InsertMembershipAsync(database, TenantDatabaseFixture.TenantB, database.UnitsOfB[1], other, TeamRole.Secretary);
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await SetAsync(connection, user: owner, tenant: TenantDatabaseFixture.TenantA);

        await using var command = new NpgsqlCommand("SELECT count(*) FROM identity.unit_memberships WHERE user_id = @other", connection);
        command.Parameters.AddWithValue("other", other);

        Assert.Equal(0L, await command.ExecuteScalarAsync(Ct));
    }

    [Fact]
    public async Task Insert_for_another_tenant_is_rejected_by_policy()
    {
        var user = await ArrangeUserWithMembershipsInBothTenantsAsync();
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await SetAsync(connection, user: user, tenant: TenantDatabaseFixture.TenantA);
        await using var command = new NpgsqlCommand(
            "INSERT INTO identity.unit_memberships (id, tenant_id, unit_id, user_id, role, created_at) VALUES (gen_random_uuid(), @tenant, @unit, @user, 'admin', now())",
            connection);
        command.Parameters.AddWithValue("tenant", TenantDatabaseFixture.TenantB);
        command.Parameters.AddWithValue("unit", database.UnitsOfB[0]);
        command.Parameters.AddWithValue("user", user);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(Ct));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    [Fact]
    public async Task Self_policy_never_allows_updating_or_deleting_own_rows_of_another_tenant()
    {
        var user = await ArrangeUserWithMembershipsInBothTenantsAsync();
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);
        await SetAsync(connection, user: user, tenant: TenantDatabaseFixture.TenantA);

        await using var update = new NpgsqlCommand("UPDATE identity.unit_memberships SET role = 'admin' WHERE tenant_id = @b", connection);
        update.Parameters.AddWithValue("b", TenantDatabaseFixture.TenantB);
        await using var delete = new NpgsqlCommand("DELETE FROM identity.unit_memberships WHERE tenant_id = @b", connection);
        delete.Parameters.AddWithValue("b", TenantDatabaseFixture.TenantB);

        Assert.Equal(0, await update.ExecuteNonQueryAsync(Ct));
        Assert.Equal(0, await delete.ExecuteNonQueryAsync(Ct));
    }

    [Fact]
    public async Task Without_user_and_tenant_nothing_is_visible()
    {
        await ArrangeUserWithMembershipsInBothTenantsAsync();
        await using var connection = await TenantDatabaseFixture.OpenAsync(database.AppConnectionString);

        Assert.Empty(await TenantsOfMembershipsAsync(connection));
    }

    private async Task<Guid> ArrangeUserWithMembershipsInBothTenantsAsync()
    {
        var user = Guid.NewGuid();
        await IdentityTestData.InsertUserAsync(database, user);
        await IdentityTestData.InsertMembershipAsync(database, TenantDatabaseFixture.TenantA, database.UnitsOfA[0], user, TeamRole.Clinician);
        await IdentityTestData.InsertMembershipAsync(database, TenantDatabaseFixture.TenantB, database.UnitsOfB[0], user, TeamRole.Admin);
        return user;
    }

    private static async Task SetAsync(NpgsqlConnection connection, Guid? user = null, Guid? tenant = null)
    {
        await using var command = new NpgsqlCommand(
            "SELECT set_config('app.user_id', @user, false), set_config('app.tenant_id', @tenant, false)",
            connection);
        command.Parameters.AddWithValue("user", user?.ToString() ?? string.Empty);
        command.Parameters.AddWithValue("tenant", tenant?.ToString() ?? string.Empty);
        await command.ExecuteNonQueryAsync(Ct);
    }

    private static async Task<List<Guid>> TenantsOfMembershipsAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand("SELECT DISTINCT tenant_id FROM identity.unit_memberships", connection);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var tenants = new List<Guid>();
        while (await reader.ReadAsync(Ct))
        {
            tenants.Add(reader.GetGuid(0));
        }

        return tenants;
    }
}
