using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Privacy;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Identity;

/// <summary>Who can never join a team by invitation: the super admin and a patient account.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class InvitationAccountRulesTests(ApiFixture api) : PrivacyTestBase(api)
{
    private Task<HttpResponseMessage> InviteAsync(string admin, string email) =>
        Client.SendAsync(HttpMethod.Post, "/api/invitations", admin, new { email, role = "clinician", unitId = UnitOf(TenantA) });

    private Task<string> MailedTokenAsync(string email) =>
        ScalarAsync<string>(
            "SELECT payload->>'token' FROM notifications.outbox_messages WHERE type = 'team.invitation' AND status = 'pending' AND payload->>'email' = @e ORDER BY created_at DESC, id DESC LIMIT 1",
            ("e", email));

    [Fact]
    public async Task Super_admin_cannot_be_invited_and_a_forced_invitation_is_not_accepted()
    {
        var (superId, email) = await NewUserAsync(isPlatformAdmin: true);
        var admin = await TokenAsync(TeamRole.Admin);

        Assert.Equal(HttpStatusCode.Conflict, (await InviteAsync(admin, email)).StatusCode);

        // An invitation planted straight in the database still cannot be used.
        await ScalarAsync<long>(
            """
            WITH i AS (INSERT INTO identity.invitations (id, tenant_id, unit_id, email, role, token_hash, status, expires_at, invited_by, created_at, updated_at)
            VALUES (gen_random_uuid(), @t, @u, @e, 'clinician', @h, 'pending', now() + interval '1 day', gen_random_uuid(), now(), now()) RETURNING 1) SELECT count(*) FROM i
            """,
            ("t", TenantA), ("u", UnitOf(TenantA)), ("e", email), ("h", Clinical.Identity.Invitations.InvitationTokens.Hash(PlantedToken)));
        var accept = await Client.SendAsync(HttpMethod.Post, "/api/invitations/accept", null, new { token = PlantedToken });

        Assert.Equal(HttpStatusCode.NotFound, accept.StatusCode);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM identity.unit_memberships WHERE user_id = @u", ("u", superId)));
    }

    private static string PlantedToken => Clinical.Identity.Invitations.InvitationTokens.Build(TenantA, new byte[32]);

    [Fact]
    public async Task Account_linked_to_a_patient_cannot_join_a_team()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);
        var admin = await TokenAsync(TeamRole.Admin);
        Assert.Equal(HttpStatusCode.Created, (await InviteAsync(admin, subject.Email)).StatusCode);

        var accept = await Client.SendAsync(HttpMethod.Post, "/api/invitations/accept", null, new { token = await MailedTokenAsync(subject.Email) });

        await AssertConflictCodeAsync(accept, "invitation-patient-account");
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM identity.unit_memberships WHERE user_id = @u", ("u", subject.UserId)));
        Assert.Equal("pending", await ScalarAsync<string>("SELECT status FROM identity.invitations WHERE email = @e", ("e", subject.Email)));
    }

    private static async Task AssertConflictCodeAsync(HttpResponseMessage response, string code)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal(code, body.GetProperty("code").GetString());
    }
}
