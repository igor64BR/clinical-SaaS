using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Clinical.IntegrationTests.Support;
using Microsoft.AspNetCore.Identity;

namespace Clinical.IntegrationTests.Identity;

[Collection(ApiTestGroup.Name)]
public sealed class LoginTests(ApiFixture api) : ApiTestBase(api)
{
    [Fact]
    public async Task Login_with_one_org_returns_token_with_tenant_unit_and_15_minute_lifetime()
    {
        var (userId, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));

        var (response, session) = await Client.LoginAsync(email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var jwt = session!.Jwt();
        Assert.Equal(userId.ToString(), jwt.Claim("sub"));
        Assert.Equal(TenantA.ToString(), jwt.Claim("tid"));
        Assert.Equal(Database.UnitsOfA[0].ToString(), jwt.Claim("uid"));
        Assert.NotNull(jwt.Claim("sid"));
        Assert.Equal(TimeSpan.FromMinutes(15), jwt.ValidTo - jwt.ValidFrom);
        Assert.Equal(900, session!.ExpiresInSeconds);
        Assert.Equal(TenantA, session.OrganizationId);
        Assert.Single(session.Organizations);
    }

    [Fact]
    public async Task Access_token_carries_only_the_agreed_claims_and_no_permissions()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Admin));

        var session = await Client.LoginOkAsync(email);

        var types = session.Jwt().Claims.Select(c => c.Type).Order().ToList();
        Assert.Equal(["aud", "exp", "iat", "iss", "jti", "nbf", "sid", "sub", "tid", "uid"], types);
    }

    [Fact]
    public async Task Login_with_several_orgs_has_no_tenant_and_data_endpoints_answer_403()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary), (TenantB, Database.UnitsOfB[0], TeamRole.Secretary));

        var session = await Client.LoginOkAsync(email);

        Assert.Null(session.Jwt().Claim("tid"));
        Assert.Null(session.OrganizationId);
        Assert.Equal(2, session.Organizations.Count);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client.SendAsync(HttpMethod.Get, "/api/units", session.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.SendAsync(HttpMethod.Get, "/api/me/organizations", session.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Unknown_email_and_wrong_password_answer_the_same()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));

        var (unknown, _) = await Client.LoginAsync($"nobody-{Guid.NewGuid()}@example.test");
        var (wrong, _) = await Client.LoginAsync(email, "Wrong-password-1");

        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(await WithoutTraceAsync(unknown), await WithoutTraceAsync(wrong));
    }

    [Fact]
    public async Task Five_failures_lock_the_account_even_for_the_right_password()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));
        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await Client.LoginAsync(email, "Wrong-password-1")).Response.StatusCode);
        }

        var (response, _) = await Client.LoginAsync(email);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Failures_older_than_15_minutes_do_not_count_toward_the_lock()
    {
        var (_, email) = await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary));
        try
        {
            for (var attempt = 0; attempt < 4; attempt++)
            {
                await Client.LoginAsync(email, "Wrong-password-1");
            }

            Api.Clock.Offset = TimeSpan.FromMinutes(16);
            await Client.LoginAsync(email, "Wrong-password-1");

            Assert.Equal(HttpStatusCode.OK, (await Client.LoginAsync(email)).Response.StatusCode);
        }
        finally
        {
            Api.Clock.Offset = TimeSpan.Zero;
        }
    }

    [Fact]
    public async Task Missing_fields_answer_400()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "", password = "" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Password_shorter_than_10_characters_is_rejected_by_the_account_rules()
    {
        await using var scope = Api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var result = await users.CreateAsync(new AppUser { UserName = "short@example.test", Email = "short@example.test" }, "123456789");

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.Code == nameof(IdentityErrorDescriber.PasswordTooShort));
    }

    [Fact]
    public async Task Login_is_rate_limited_per_ip()
    {
        await using var limited = new LimitedApiFactory(Api);
        var client = limited.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var attempt = 0; attempt < 4; attempt++)
        {
            statuses.Add((await client.LoginAsync("nobody@example.test")).Response.StatusCode);
        }

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests, HttpStatusCode.TooManyRequests], statuses);
    }

    private static async Task<string> WithoutTraceAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>(Ct);
        body!.Remove("traceId");
        return System.Text.Json.JsonSerializer.Serialize(body);
    }
}
