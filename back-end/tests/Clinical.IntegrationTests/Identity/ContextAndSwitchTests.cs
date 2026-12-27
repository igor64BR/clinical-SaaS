using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Authorization;
using Clinical.Identity.Contracts;
using Clinical.Identity.Endpoints;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Identity;

[Collection(ApiTestGroup.Name)]
public sealed class ContextAndSwitchTests(ApiFixture api) : ApiTestBase(api)
{
    private static readonly string[] SecretaryPermissions =
        [Permissions.UnitsRead, Permissions.PatientsRead, Permissions.PatientsWrite, Permissions.PatientsChangeDocument, Permissions.CatalogRead, Permissions.SchedulingRead, Permissions.SchedulingWrite, Permissions.SchedulingWriteUnit, Permissions.PaymentsRead, Permissions.PaymentsWrite, Permissions.NotificationsRead, Permissions.IndicatorsRead, Permissions.PrivacyRequestsManage];

    private async Task<MeContextResponse> ContextAsync(string accessToken)
    {
        var response = await Client.SendAsync(HttpMethod.Get, "/api/me/context", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<MeContextResponse>(Ct))!;
    }

    [Fact]
    public async Task Select_organization_with_membership_reissues_access_and_refresh()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary), (TenantB, Database.UnitsOfB[0], TeamRole.Secretary));
        var (login, maybeSession) = await Client.LoginAsync(email);
        var session = maybeSession!;

        var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/select-organization", session.AccessToken, new { organizationId = TenantB });
        var selected = await response.Content.ReadFromJsonAsync<SessionResponse>(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(selected);
        Assert.Equal(TenantB.ToString(), selected.Jwt().Claim("tid"));
        Assert.Equal(Database.UnitsOfB[0].ToString(), selected.Jwt().Claim("uid"));
        Assert.Equal(session.Jwt().Claim("sid"), selected.Jwt().Claim("sid"));
        var newRefresh = response.RefreshCookieFrom();
        Assert.NotEqual(login.RefreshCookieFrom(), newRefresh);
        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: newRefresh)).StatusCode);
    }

    [Fact]
    public async Task Select_organization_without_membership_is_403_audited_and_changes_nothing()
    {
        var (userId, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));
        var session = await Client.LoginOkAsync(email);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/select-organization", session.AccessToken, new { organizationId = TenantB });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(1L, await ScalarAsync<long>(
            "SELECT count(*) FROM audit.access_denied_events WHERE user_id = @u AND permission = 'auth.select-organization' AND tenant_id = @t",
            ("u", userId), ("t", TenantA)));
        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Get, "/api/units", session.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Switch_unit_in_the_same_org_reissues_token_without_new_login()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary), (TenantA, Database.UnitsOfA[1], TeamRole.Secretary));
        var session = await Client.LoginOkAsync(email);
        var other = Guid.Parse(session.Jwt().Claim("uid")!) == Database.UnitsOfA[0] ? Database.UnitsOfA[1] : Database.UnitsOfA[0];

        var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/switch-unit", session.AccessToken, new { unitId = other });
        var switched = await response.Content.ReadFromJsonAsync<SessionResponse>(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(switched);
        Assert.Equal(other.ToString(), switched.Jwt().Claim("uid"));
        Assert.Equal(other, (await ContextAsync(switched.AccessToken)).ActiveUnit!.Id);
    }

    [Fact]
    public async Task Switch_unit_to_another_tenant_is_403_and_leaks_nothing()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary), (TenantB, Database.UnitsOfB[0], TeamRole.Secretary));
        var session = await Client.LoginOkAsync(email);
        var inA = await Client.SendAsync(HttpMethod.Post, "/api/auth/select-organization", session.AccessToken, new { organizationId = TenantA });
        var tokenA = (await inA.Content.ReadFromJsonAsync<SessionResponse>(Ct))!.AccessToken;

        var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/switch-unit", tokenA, new { unitId = Database.UnitsOfB[0] });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain(Database.UnitsOfB[0].ToString(), await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Switch_unit_to_an_inactive_unit_is_403()
    {
        var inactive = await IdentityTestData.InsertUnitAsync(Database, TenantA, "Closed unit", isActive: false);
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary), (TenantA, inactive, TeamRole.Secretary));
        var session = await Client.LoginOkAsync(email);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/switch-unit", session.AccessToken, new { unitId = inactive });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Login_never_activates_an_inactive_unit()
    {
        var inactive = await IdentityTestData.InsertUnitAsync(Database, TenantA, "AAA closed first", isActive: false);
        var (_, email) = await NewUserAsync(false, (TenantA, inactive, TeamRole.Secretary), (TenantA, Database.UnitsOfA[1], TeamRole.Secretary));

        var session = await Client.LoginOkAsync(email);

        Assert.Equal(Database.UnitsOfA[1].ToString(), session.Jwt().Claim("uid"));
    }

    [Fact]
    public async Task Organization_dto_carries_slug_on_login_select_organization_and_context()
    {
        var slugA = await ScalarAsync<string>("SELECT slug FROM organizations.tenants WHERE id = @t", ("t", TenantA));
        var slugB = await ScalarAsync<string>("SELECT slug FROM organizations.tenants WHERE id = @t", ("t", TenantB));
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary), (TenantB, Database.UnitsOfB[0], TeamRole.Secretary));

        var session = await Client.LoginOkAsync(email);
        Assert.Equal(slugA, session.Organizations.Single(o => o.Id == TenantA).Slug);
        Assert.Equal(slugB, session.Organizations.Single(o => o.Id == TenantB).Slug);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/select-organization", session.AccessToken, new { organizationId = TenantB });
        var selected = await response.Content.ReadFromJsonAsync<SessionResponse>(Ct);
        Assert.Equal(slugB, selected!.Organizations.Single(o => o.Id == TenantB).Slug);

        var context = await ContextAsync(selected.AccessToken);
        Assert.Equal(slugB, context.Organization!.Slug);

        var listed = await (await Client.SendAsync(HttpMethod.Get, "/api/me/organizations", session.AccessToken)).Content.ReadFromJsonAsync<List<OrganizationDto>>(Ct);
        Assert.Equal(slugA, listed!.Single(o => o.Id == TenantA).Slug);
    }

    [Fact]
    public async Task Organizations_endpoint_lists_only_orgs_with_membership()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));
        var session = await Client.LoginOkAsync(email);

        var response = await Client.SendAsync(HttpMethod.Get, "/api/me/organizations", session.AccessToken);
        var organizations = await response.Content.ReadFromJsonAsync<List<OrganizationDto>>(Ct);

        Assert.Equal([TenantA], organizations!.Select(o => o.Id));
    }

    [Fact]
    public async Task Admin_context_has_unit_management_and_no_clinical_permission()
    {
        var (userId, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Admin));
        var session = await Client.LoginOkAsync(email);

        var context = await ContextAsync(session.AccessToken);

        Assert.Equal(userId, context.User.Id);
        Assert.Equal(TenantA, context.Organization!.Id);
        Assert.Contains(Permissions.UnitsManage, context.Permissions);
        Assert.DoesNotContain(Permissions.ClinicalRecordsRead, context.Permissions);
        Assert.Equal(["admin"], context.Roles);
    }

    [Fact]
    public async Task Different_roles_per_unit_give_different_permissions()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Clinician), (TenantA, Database.UnitsOfA[1], TeamRole.Admin));
        var session = await Client.LoginOkAsync(email);
        var first = Guid.Parse(session.Jwt().Claim("uid")!);
        var second = first == Database.UnitsOfA[0] ? Database.UnitsOfA[1] : Database.UnitsOfA[0];

        var contextFirst = await ContextAsync(session.AccessToken);
        var switched = await (await Client.SendAsync(HttpMethod.Post, "/api/auth/switch-unit", session.AccessToken, new { unitId = second }))
            .Content.ReadFromJsonAsync<SessionResponse>(Ct);
        var contextSecond = await ContextAsync(switched!.AccessToken);

        var clinicianContext = first == Database.UnitsOfA[0] ? contextFirst : contextSecond;
        var adminContext = first == Database.UnitsOfA[0] ? contextSecond : contextFirst;
        Assert.Equal(["clinician"], clinicianContext.Roles);
        Assert.DoesNotContain(Permissions.UnitsManage, clinicianContext.Permissions);
        Assert.Contains(Permissions.ClinicalRecordsRead, clinicianContext.Permissions);
        Assert.Equal(["admin"], adminContext.Roles);
        Assert.Contains(Permissions.UnitsManage, adminContext.Permissions);
        Assert.Equal(2, adminContext.Units.Count);
    }

    [Fact]
    public async Task Two_roles_in_the_same_unit_get_the_union_of_permissions()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Clinician), (TenantA, Database.UnitsOfA[0], TeamRole.Admin));
        var session = await Client.LoginOkAsync(email);

        var context = await ContextAsync(session.AccessToken);

        Assert.Equal(["admin", "clinician"], context.Roles.Order());
        string[] expected = [Permissions.CatalogManage, Permissions.CatalogRead, Permissions.ClinicalRecordsRead, Permissions.DentistryCatalogManage, Permissions.DentistryRead, Permissions.DentistryWrite, Permissions.MedicalRecordsRead, Permissions.MedicalRecordsWrite, Permissions.NotificationsRead, Permissions.PatientsChangeDocument, Permissions.PatientsRead, Permissions.PatientsWrite, Permissions.PaymentsRead, Permissions.PaymentsWrite, Permissions.SchedulingManageHours, Permissions.SchedulingRead, Permissions.SchedulingWrite, Permissions.SchedulingWriteUnit, Permissions.UnitsManage, Permissions.UnitsRead, Permissions.PrivacyRequestsManage, Permissions.PrivacyErase, Permissions.InvitationsManage, Permissions.ProfessionalRegistriesManage, Permissions.IndicatorsRead];
        Assert.Equal(expected.Order(), context.Permissions.Order());
    }

    [Fact]
    public async Task Patient_context_has_no_org_and_no_permissions()
    {
        var (_, email) = await NewUserAsync();
        var session = await Client.LoginOkAsync(email);

        var context = await ContextAsync(session.AccessToken);

        Assert.Null(context.Organization);
        Assert.Null(context.ActiveUnit);
        Assert.Empty(context.Permissions);
        Assert.Equal(AccountKind.Patient, context.AccountKind);
    }

    [Theory]
    [InlineData(TeamRole.Secretary)]
    [InlineData(TeamRole.Clinician)]
    [InlineData(TeamRole.Admin)]
    public async Task Team_member_context_is_team_kind(TeamRole role)
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], role));
        var session = await Client.LoginOkAsync(email);

        var context = await ContextAsync(session.AccessToken);

        Assert.Equal(AccountKind.Team, context.AccountKind);
        Assert.NotNull(context.Organization);
    }

    [Fact]
    public async Task Team_member_without_active_org_is_still_team_kind()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary), (TenantB, Database.UnitsOfB[0], TeamRole.Secretary));
        var (_, maybeSession) = await Client.LoginAsync(email);

        var context = await ContextAsync(maybeSession!.AccessToken);

        Assert.Null(maybeSession.Jwt().Claim("tid"));
        Assert.Equal(AccountKind.Team, context.AccountKind);
        Assert.Null(context.Organization);
        Assert.Empty(context.Permissions);
    }

    [Fact]
    public async Task Membership_only_in_org_b_is_team_kind_without_leaking_org_a()
    {
        var (_, email) = await NewUserAsync(false, (TenantB, Database.UnitsOfB[0], TeamRole.Admin));
        var session = await Client.LoginOkAsync(email);

        var context = await ContextAsync(session.AccessToken);

        Assert.Equal(AccountKind.Team, context.AccountKind);
        Assert.Equal(TenantB, context.Organization!.Id);
        Assert.DoesNotContain(context.Units, unit => Database.UnitsOfA.Contains(unit.Id));
    }

    [Fact]
    public async Task Super_admin_with_membership_is_platform_kind()
    {
        var (_, email) = await NewUserAsync(true, (TenantA, Database.UnitsOfA[0], TeamRole.Admin));
        var session = await Client.LoginOkAsync(email);

        var context = await ContextAsync(session.AccessToken);

        Assert.Equal(AccountKind.Platform, context.AccountKind);
    }

    [Fact]
    public async Task Super_admin_context_has_no_team_permissions()
    {
        var (_, email) = await NewUserAsync(isPlatformAdmin: true);
        var session = await Client.LoginOkAsync(email);

        var context = await ContextAsync(session.AccessToken);

        Assert.Equal(AccountKind.Platform, context.AccountKind);
        Assert.Empty(context.Permissions);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, "/api/units", session.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Removed_membership_makes_a_still_valid_token_lose_access()
    {
        var (userId, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Admin));
        var session = await Client.LoginOkAsync(email);
        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Get, "/api/units", session.AccessToken)).StatusCode);

        await IdentityTestData.DeleteMembershipsAsync(Database, userId);

        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, "/api/units", session.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Admin_secretary_and_super_admin_never_hold_clinical_permissions()
    {
        Assert.DoesNotContain(Permissions.ClinicalRecordsRead, RolePermissionMap.For(TeamRole.Admin));
        Assert.DoesNotContain(Permissions.ClinicalRecordsRead, RolePermissionMap.For(TeamRole.Secretary));
        Assert.DoesNotContain(Permissions.MedicalRecordsRead, RolePermissionMap.For(TeamRole.Admin));
        Assert.DoesNotContain(Permissions.MedicalRecordsWrite, RolePermissionMap.For(TeamRole.Admin));
        Assert.DoesNotContain(Permissions.MedicalRecordsRead, RolePermissionMap.For(TeamRole.Secretary));
        Assert.DoesNotContain(Permissions.MedicalRecordsWrite, RolePermissionMap.For(TeamRole.Secretary));
        Assert.Contains(Permissions.MedicalRecordsRead, RolePermissionMap.For(TeamRole.Clinician));
        Assert.Contains(Permissions.MedicalRecordsWrite, RolePermissionMap.For(TeamRole.Clinician));
        Assert.Equal(SecretaryPermissions, RolePermissionMap.For(TeamRole.Secretary));
        Assert.DoesNotContain(Permissions.PaymentsRead, RolePermissionMap.For(TeamRole.Clinician));
        Assert.DoesNotContain(Permissions.PaymentsWrite, RolePermissionMap.For(TeamRole.Clinician));
        Assert.Contains(Permissions.PaymentsWrite, RolePermissionMap.For(TeamRole.Admin));
        await Task.CompletedTask;
    }

    [Fact]
    public void Dentistry_permissions_follow_the_role_split()
    {
        Assert.Contains(Permissions.DentistryRead, RolePermissionMap.For(TeamRole.Clinician));
        Assert.Contains(Permissions.DentistryWrite, RolePermissionMap.For(TeamRole.Clinician));
        Assert.DoesNotContain(Permissions.DentistryCatalogManage, RolePermissionMap.For(TeamRole.Clinician));
        Assert.Contains(Permissions.DentistryCatalogManage, RolePermissionMap.For(TeamRole.Admin));
        Assert.DoesNotContain(Permissions.DentistryRead, RolePermissionMap.For(TeamRole.Admin));
        Assert.DoesNotContain(Permissions.DentistryWrite, RolePermissionMap.For(TeamRole.Admin));
        Assert.DoesNotContain(Permissions.DentistryRead, RolePermissionMap.For(TeamRole.Secretary));
        Assert.DoesNotContain(Permissions.DentistryWrite, RolePermissionMap.For(TeamRole.Secretary));
        Assert.DoesNotContain(Permissions.DentistryCatalogManage, RolePermissionMap.For(TeamRole.Secretary));
    }

    [Fact]
    public async Task Requests_without_a_valid_token_answer_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.SendAsync(HttpMethod.Get, "/api/me/context", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.SendAsync(HttpMethod.Get, "/api/me/context", "not-a-jwt")).StatusCode);
    }

    [Fact]
    public async Task Expired_access_token_answers_401()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));
        var session = await Client.LoginOkAsync(email);
        try
        {
            Api.Clock.Offset = TimeSpan.FromMinutes(16);

            Assert.Equal(HttpStatusCode.Unauthorized, (await Client.SendAsync(HttpMethod.Get, "/api/me/context", session.AccessToken)).StatusCode);
        }
        finally
        {
            Api.Clock.Offset = TimeSpan.Zero;
        }
    }
}
