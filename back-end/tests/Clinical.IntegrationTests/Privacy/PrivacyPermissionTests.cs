using System.Net;
using Clinical.Identity.Authorization;
using Clinical.Identity.Contracts;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Privacy;

/// <summary>Permission catalog of the data subject rights (task 1.1).</summary>
[Collection(ApiTestGroup.Name)]
public sealed class PrivacyPermissionTests(ApiFixture api) : PrivacyTestBase(api)
{
    [Fact]
    public void Secretary_and_admin_manage_requests_and_only_admin_erases()
    {
        Assert.Contains(Permissions.PrivacyRequestsManage, RolePermissionMap.For(TeamRole.Secretary));
        Assert.Contains(Permissions.PrivacyRequestsManage, RolePermissionMap.For(TeamRole.Admin));
        Assert.DoesNotContain(Permissions.PrivacyErase, RolePermissionMap.For(TeamRole.Secretary));
        Assert.Contains(Permissions.PrivacyErase, RolePermissionMap.For(TeamRole.Admin));
    }

    [Fact]
    public void Clinician_and_super_admin_get_nothing_new_and_self_is_never_in_a_role()
    {
        var added = new[] { Permissions.PrivacyRequestsManage, Permissions.PrivacyErase, Permissions.PrivacySelf };

        Assert.Empty(RolePermissionMap.For(TeamRole.Clinician).Intersect(added));
        Assert.Empty(Permissions.Platform.Intersect(added));
        foreach (var role in Enum.GetValues<TeamRole>())
        {
            Assert.DoesNotContain(Permissions.PrivacySelf, RolePermissionMap.For(role));
        }
    }

    [Fact]
    public async Task Account_without_linked_patient_gets_403_on_self_endpoint_and_denial_is_audited()
    {
        var (userId, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));
        var token = (await Client.LoginOkAsync(email)).AccessToken;

        var response = await Client.SendAsync(HttpMethod.Get, "/api/me/privacy", token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>(
            "SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u AND permission = 'privacy.self'", ("u", userId)));
    }

    [Fact]
    public async Task Linked_account_reaches_self_endpoint()
    {
        var subject = await NewLinkedSubjectAsync(TenantA);

        var response = await Client.SendAsync(HttpMethod.Get, "/api/me/privacy", subject.Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Clinician_and_admin_cannot_use_the_self_endpoint_without_a_link()
    {
        var clinician = await TokenAsync(TeamRole.Clinician);
        var admin = await TokenAsync(TeamRole.Admin);

        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, "/api/me/privacy", clinician)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, "/api/me/privacy", admin)).StatusCode);
    }
}
