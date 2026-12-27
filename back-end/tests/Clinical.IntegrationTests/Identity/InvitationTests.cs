using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Authorization;
using Clinical.Identity.Contracts;
using Clinical.Identity.Invitations;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Identity;

/// <summary>RF-IAM-07: team invitations (admin side, accept side, isolation).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class InvitationTests(ApiFixture api) : ApiTestBase(api)
{
    private const string Password = "Chosen-password-5";

    private Guid UnitOf(Guid tenant) => tenant == TenantA ? Database.UnitsOfA[0] : Database.UnitsOfB[0];

    private async Task<string> TokenAsync(TeamRole role, Guid? tenant = null)
    {
        var tenantId = tenant ?? TenantA;
        var (_, email) = await NewUserAsync(false, (tenantId, UnitOf(tenantId), role));
        return (await Client.LoginOkAsync(email)).AccessToken;
    }

    private static string NewEmail() => $"convidado-{Guid.NewGuid():N}@example.test";

    private Task<HttpResponseMessage> CreateAsync(string token, string email, string role = "secretary", Guid? unit = null, Guid? tenant = null) =>
        Client.SendAsync(HttpMethod.Post, "/api/invitations", token, new { email, role, unitId = unit ?? UnitOf(tenant ?? TenantA) });

    private async Task<InvitationResponse> CreateOkAsync(string token, string email, string role = "secretary", Guid? tenant = null)
    {
        var response = await CreateAsync(token, email, role, tenant: tenant);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<InvitationResponse>(Ct))!;
    }

    /// <summary>Token of the pending invitation e-mail, as the recipient reads it (from the outbox).</summary>
    private Task<string> MailedTokenAsync(string email) =>
        ScalarAsync<string>(
            "SELECT payload->>'token' FROM notifications.outbox_messages WHERE type = 'team.invitation' AND status = 'pending' AND payload->>'email' = @e ORDER BY created_at DESC, id DESC LIMIT 1",
            ("e", email));

    private Task<HttpResponseMessage> PreviewAsync(string token) =>
        Client.SendAsync(HttpMethod.Get, $"/api/invitations/accept/{Uri.EscapeDataString(token)}", null);

    private Task<HttpResponseMessage> AcceptAsync(string token, string? name = "Maria Souza", string? password = Password) =>
        Client.SendAsync(HttpMethod.Post, "/api/invitations/accept", null, new { token, name, password });

    private async Task<IReadOnlyList<InvitationResponse>> ListAsync(string token)
    {
        var response = await Client.SendAsync(HttpMethod.Get, "/api/invitations", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<InvitationResponse>>(Ct))!;
    }

    [Fact]
    public async Task Admin_creates_an_invitation_that_lasts_7_days_and_queues_the_mail()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var email = NewEmail();

        var created = await CreateOkAsync(admin, email.ToUpperInvariant(), "Clinician");

        Assert.Equal(email, created.Email);
        Assert.Equal("clinician", created.Role);
        Assert.Equal("pending", created.Status);
        Assert.Equal(UnitOf(TenantA), created.UnitId);
        Assert.InRange((created.ExpiresAt - DateTimeOffset.UtcNow).TotalDays, 6.99, 7.01);
        var token = await MailedTokenAsync(email);
        Assert.Equal(InvitationTokens.Hash(token), await ScalarAsync<string>("SELECT token_hash FROM identity.invitations WHERE id = @i", ("i", created.Id)));
        Assert.Equal(TenantA, await ScalarAsync<Guid>("SELECT tenant_id FROM identity.invitations WHERE id = @i", ("i", created.Id)));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM identity.invitations WHERE token_hash = @t", ("t", token)));
    }

    [Theory]
    [InlineData("not-an-email", "secretary", true)]
    [InlineData("a@example.test", "superadmin", true)]
    [InlineData("a@example.test", "patient", true)]
    [InlineData("a@example.test", "", true)]
    public async Task Invalid_input_is_a_validation_error(string email, string role, bool ownUnit)
    {
        var admin = await TokenAsync(TeamRole.Admin);

        var response = await CreateAsync(admin, email, role, ownUnit ? UnitOf(TenantA) : Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unit_of_another_organization_is_rejected()
    {
        var admin = await TokenAsync(TeamRole.Admin);

        var response = await CreateAsync(admin, NewEmail(), "secretary", UnitOf(TenantB));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Inactive_unit_is_rejected()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var inactive = await IdentityTestData.InsertUnitAsync(Database, TenantA, "Inativa", isActive: false);

        Assert.Equal(HttpStatusCode.BadRequest, (await CreateAsync(admin, NewEmail(), "secretary", inactive)).StatusCode);
    }

    [Fact]
    public async Task Same_pending_invitation_and_existing_role_are_conflicts()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var email = NewEmail();
        await CreateOkAsync(admin, email);

        await AssertConflictCodeAsync(await CreateAsync(admin, email), "invitation-duplicate");
        Assert.Equal(HttpStatusCode.Created, (await CreateAsync(admin, email, "clinician")).StatusCode);
        var (_, member) = await NewUserAsync(false, (TenantA, UnitOf(TenantA), TeamRole.Clinician));
        await AssertConflictCodeAsync(await CreateAsync(admin, member, "clinician"), "invitation-duplicate");
    }

    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Clinician)]
    public async Task Only_admin_manages_invitations(TeamRole role)
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var invitation = await CreateOkAsync(admin, NewEmail());
        var other = await TokenAsync(role);

        Assert.Equal(HttpStatusCode.Forbidden, (await CreateAsync(other, NewEmail())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, "/api/invitations", other)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{invitation.Id}/resend", other)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{invitation.Id}/revoke", other)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.SendAsync(HttpMethod.Get, "/api/invitations", null)).StatusCode);
    }

    [Fact]
    public void Only_the_admin_role_holds_the_permission()
    {
        Assert.Contains(Permissions.InvitationsManage, RolePermissionMap.For(TeamRole.Admin));
        Assert.DoesNotContain(Permissions.InvitationsManage, RolePermissionMap.For(TeamRole.Secretary));
        Assert.DoesNotContain(Permissions.InvitationsManage, RolePermissionMap.For(TeamRole.Clinician));
    }

    [Fact]
    public async Task Tenants_never_see_or_touch_each_others_invitations()
    {
        var adminA = await TokenAsync(TeamRole.Admin, TenantA);
        var adminB = await TokenAsync(TeamRole.Admin, TenantB);
        var a = await CreateOkAsync(adminA, NewEmail(), tenant: TenantA);
        var b = await CreateOkAsync(adminB, NewEmail(), tenant: TenantB);

        await TenantIsolationAssertions.AssertReadIsolatedAsync(
            async tenant => (await ListAsync(tenant == TenantA ? adminA : adminB)).Select(i => i.Id).ToList(),
            TenantA,
            (await ListAsync(adminA)).Select(i => i.Id).ToList(),
            TenantB,
            (await ListAsync(adminB)).Select(i => i.Id).ToList());
        Assert.DoesNotContain(b.Id, (await ListAsync(adminA)).Select(i => i.Id));
        Assert.DoesNotContain(a.Id, (await ListAsync(adminB)).Select(i => i.Id));
        var tokenOfA = await MailedTokenAsync(a.Email);

        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{a.Id}/resend", adminB)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{a.Id}/revoke", adminB)).StatusCode);
        Assert.Equal("pending", await ScalarAsync<string>("SELECT status FROM identity.invitations WHERE id = @i", ("i", a.Id)));
        Assert.Equal(tokenOfA, await MailedTokenAsync(a.Email));
    }

    [Fact]
    public async Task Token_of_one_tenant_with_the_prefix_of_another_finds_nothing()
    {
        var adminA = await TokenAsync(TeamRole.Admin, TenantA);
        var created = await CreateOkAsync(adminA, NewEmail());
        var token = await MailedTokenAsync(created.Email);
        var forged = InvitationTokens.Build(TenantB, Convert.FromBase64String(PadBase64(token[(token.IndexOf('.', StringComparison.Ordinal) + 1)..])));

        Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync(forged)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AcceptAsync(forged)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PreviewAsync(token)).StatusCode);
    }

    private static string PadBase64(string url) => url.Replace('-', '+').Replace('_', '/') + new string('=', (4 - (url.Length % 4)) % 4);

    [Fact]
    public async Task Resend_issues_a_new_token_and_kills_the_old_one()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var created = await CreateOkAsync(admin, NewEmail());
        var oldToken = await MailedTokenAsync(created.Email);
        await ScalarAsync<long>("WITH u AS (UPDATE identity.invitations SET expires_at = now() + interval '1 day' WHERE id = @i RETURNING 1) SELECT count(*) FROM u", ("i", created.Id));

        var response = await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{created.Id}/resend", admin);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resent = (await response.Content.ReadFromJsonAsync<InvitationResponse>(Ct))!;
        Assert.InRange((resent.ExpiresAt - DateTimeOffset.UtcNow).TotalDays, 6.99, 7.01);
        var newToken = await MailedTokenAsync(created.Email);
        Assert.NotEqual(oldToken, newToken);
        Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync(oldToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AcceptAsync(oldToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PreviewAsync(newToken)).StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM notifications.outbox_messages WHERE type = 'team.invitation' AND status = 'pending' AND payload->>'email' = @e", ("e", created.Email)));
    }

    [Fact]
    public async Task Expired_invitation_shows_as_expired_cannot_be_used_and_comes_back_on_resend()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var created = await CreateOkAsync(admin, NewEmail());
        var token = await MailedTokenAsync(created.Email);
        await ScalarAsync<long>("WITH u AS (UPDATE identity.invitations SET expires_at = now() - interval '1 minute' WHERE id = @i RETURNING 1) SELECT count(*) FROM u", ("i", created.Id));

        Assert.Equal("expired", (await ListAsync(admin)).Single(i => i.Id == created.Id).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync(token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AcceptAsync(token)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{created.Id}/resend", admin)).StatusCode);
        Assert.Equal("pending", (await ListAsync(admin)).Single(i => i.Id == created.Id).Status);
        Assert.Equal(HttpStatusCode.OK, (await PreviewAsync(await MailedTokenAsync(created.Email))).StatusCode);
    }

    [Fact]
    public async Task Revoked_invitation_cannot_be_accepted_or_resent()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var created = await CreateOkAsync(admin, NewEmail());
        var token = await MailedTokenAsync(created.Email);

        Assert.Equal(HttpStatusCode.NoContent, (await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{created.Id}/revoke", admin)).StatusCode);

        Assert.Equal("revoked", (await ListAsync(admin)).Single(i => i.Id == created.Id).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync(token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AcceptAsync(token)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{created.Id}/resend", admin)).StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM notifications.outbox_messages WHERE type = 'team.invitation' AND status = 'pending' AND payload->>'email' = @e", ("e", created.Email)));
        Assert.Equal(HttpStatusCode.Created, (await CreateAsync(admin, created.Email)).StatusCode);
    }

    [Fact]
    public async Task Unknown_invitation_ids_are_404()
    {
        var admin = await TokenAsync(TeamRole.Admin);

        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{Guid.NewGuid()}/resend", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{Guid.NewGuid()}/revoke", admin)).StatusCode);
    }

    [Fact]
    public async Task Preview_shows_context_and_a_masked_address_without_a_session()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var created = await CreateOkAsync(admin, NewEmail(), "admin");
        var token = await MailedTokenAsync(created.Email);

        var response = await PreviewAsync(token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<InvitationPreviewResponse>(Ct))!;
        Assert.Equal("Tenant A", body.OrganizationName);
        Assert.Equal("admin", body.Role);
        Assert.False(body.AccountExists);
        Assert.Equal($"{created.Email[0]}***{created.Email[created.Email.IndexOf('@', StringComparison.Ordinal)..]}", body.MaskedEmail);
        Assert.DoesNotContain(created.Email, await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync("garbage")).StatusCode);
    }

    [Fact]
    public async Task New_person_accepts_with_name_and_password_and_can_sign_in_with_the_role()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var created = await CreateOkAsync(admin, NewEmail(), "clinician");
        var token = await MailedTokenAsync(created.Email);

        var response = await AcceptAsync(token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.Content.ReadFromJsonAsync<AcceptInvitationResponse>(Ct))!.AccountCreated);
        var (login, session) = await Client.LoginAsync(created.Email, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(TenantA.ToString(), session!.Jwt().Claim("tid"));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM identity.unit_memberships WHERE tenant_id = @t AND unit_id = @u AND role = 'clinician' AND user_id = (SELECT id FROM identity.users WHERE email = @e)", ("t", TenantA), ("u", created.UnitId), ("e", created.Email)));
        Assert.Equal("accepted", (await ListAsync(admin)).Single(i => i.Id == created.Id).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await AcceptAsync(token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync(token)).StatusCode);
        await AssertConflictCodeAsync(await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{created.Id}/revoke", admin), "invitation-accepted");
        Assert.Equal(HttpStatusCode.Conflict, (await Client.SendAsync(HttpMethod.Post, $"/api/invitations/{created.Id}/resend", admin)).StatusCode);
    }

    [Fact]
    public async Task New_person_needs_name_and_an_acceptable_password_and_the_invitation_survives_a_rejection()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var created = await CreateOkAsync(admin, NewEmail());
        var token = await MailedTokenAsync(created.Email);

        Assert.Equal(HttpStatusCode.BadRequest, (await AcceptAsync(token, name: null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AcceptAsync(token, password: null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AcceptAsync(token, password: "short")).StatusCode);

        Assert.Equal("pending", await ScalarAsync<string>("SELECT status FROM identity.invitations WHERE id = @i", ("i", created.Id)));
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM identity.users WHERE email = @e", ("e", created.Email)));
        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(token)).StatusCode);
    }

    [Fact]
    public async Task Existing_account_is_linked_without_touching_the_password_or_the_name()
    {
        var (userId, email) = await NewUserAsync(false, (TenantB, UnitOf(TenantB), TeamRole.Secretary));
        var admin = await TokenAsync(TeamRole.Admin);
        var created = await CreateOkAsync(admin, email, "secretary");
        var token = await MailedTokenAsync(email);
        Assert.True((await (await PreviewAsync(token)).Content.ReadFromJsonAsync<InvitationPreviewResponse>(Ct))!.AccountExists);
        var hashBefore = await ScalarAsync<string>("SELECT password_hash FROM identity.users WHERE id = @i", ("i", userId));

        var response = await AcceptAsync(token, name: "Another Name", password: "Attacker-chosen-1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False((await response.Content.ReadFromJsonAsync<AcceptInvitationResponse>(Ct))!.AccountCreated);
        Assert.Equal(hashBefore, await ScalarAsync<string>("SELECT password_hash FROM identity.users WHERE id = @i", ("i", userId)));
        Assert.Equal("Test User", await ScalarAsync<string>("SELECT full_name FROM identity.users WHERE id = @i", ("i", userId)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.LoginAsync(email, "Attacker-chosen-1")).Response.StatusCode);
        var session = await Client.LoginOkAsync(email);
        Assert.Equal(2, session.Organizations.Count);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM identity.unit_memberships WHERE tenant_id = @t AND user_id = @u AND role = 'secretary'", ("t", TenantA), ("u", userId)));
        Assert.Equal("accepted", (await ListAsync(admin)).Single(i => i.Id == created.Id).Status);
    }

    [Fact]
    public async Task Existing_account_without_password_in_the_request_is_enough()
    {
        var (_, email) = await NewUserAsync();
        var admin = await TokenAsync(TeamRole.Admin);
        await CreateOkAsync(admin, email, "secretary");

        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(await MailedTokenAsync(email), name: null, password: null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.LoginAsync(email)).Response.StatusCode);
    }

    [Fact]
    public async Task Invitation_of_a_suspended_organization_cannot_be_accepted()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        var created = await CreateOkAsync(admin, NewEmail());
        var token = await MailedTokenAsync(created.Email);
        await ScalarAsync<long>("WITH u AS (UPDATE organizations.tenants SET status = 'suspended' WHERE id = @t RETURNING 1) SELECT count(*) FROM u", ("t", TenantA));
        try
        {
            Assert.Equal(HttpStatusCode.NotFound, (await PreviewAsync(token)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await AcceptAsync(token)).StatusCode);
        }
        finally
        {
            await ScalarAsync<long>("WITH u AS (UPDATE organizations.tenants SET status = 'active' WHERE id = @t RETURNING 1) SELECT count(*) FROM u", ("t", TenantA));
        }
    }

    [Fact]
    public async Task Accept_endpoints_are_limited_per_ip()
    {
        using var limited = new TightLimitsApiFactory(Api);
        using var client = limited.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/invitations/accept/x", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/invitations/accept", new { token = "x" }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync("/api/invitations/accept/x", Ct)).StatusCode);
    }

    [Fact]
    public async Task Invitations_table_has_forced_row_level_security_and_hides_rows_without_a_tenant()
    {
        var admin = await TokenAsync(TeamRole.Admin);
        await CreateOkAsync(admin, NewEmail());

        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'identity' AND c.relname = 'invitations' AND c.relrowsecurity AND c.relforcerowsecurity"));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM pg_policies WHERE schemaname = 'identity' AND tablename = 'invitations' AND policyname = 'tenant_isolation'"));
        await using var connection = await TenantDatabaseFixture.OpenAsync(Database.ApiConnectionString);
        await using var command = new Npgsql.NpgsqlCommand("SELECT count(*) FROM identity.invitations", connection);
        Assert.Equal(0L, (long)(await command.ExecuteScalarAsync(Ct))!);
    }

    [Fact]
    public async Task Writing_an_invitation_for_another_tenant_is_rejected_by_the_database()
    {
        await TenantIsolationAssertions.AssertWriteRejectedAsync(async () =>
        {
            await using var connection = await TenantDatabaseFixture.OpenAsync(Database.ApiConnectionString);
            await using var scope = new Npgsql.NpgsqlCommand($"SELECT set_config('app.tenant_id', '{TenantA}', false)", connection);
            await scope.ExecuteNonQueryAsync(Ct);
            await using var insert = new Npgsql.NpgsqlCommand(
                "INSERT INTO identity.invitations (id, tenant_id, unit_id, email, role, token_hash, status, expires_at, invited_by, created_at, updated_at) VALUES (gen_random_uuid(), @t, @u, 'x@example.test', 'admin', 'h', 'pending', now(), gen_random_uuid(), now(), now())",
                connection);
            insert.Parameters.AddWithValue("t", TenantB);
            insert.Parameters.AddWithValue("u", Guid.NewGuid());
            await insert.ExecuteNonQueryAsync(Ct);
        });
    }

    private static async Task AssertConflictCodeAsync(HttpResponseMessage response, string code)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal(code, body.GetProperty("code").GetString());
    }
}
