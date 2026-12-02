using System.Net;
using System.Net.Http.Json;
using Clinical.Identity.Contracts;
using Clinical.Identity.Endpoints;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Identity;

[Collection(ApiTestGroup.Name)]
public sealed class RefreshTests(ApiFixture api) : ApiTestBase(api)
{
    private async Task<string> NewSecretaryEmailAsync() =>
        (await NewUserAsync(false, (TenantA, Database.UnitsOfA[0], TeamRole.Secretary))).Email;

    [Fact]
    public async Task Web_login_sets_httponly_secure_strict_cookie_and_keeps_refresh_out_of_the_body()
    {
        var (response, session) = await Client.LoginAsync(await NewSecretaryEmailAsync());

        var cookie = response.SetCookieHeader()!.ToLowerInvariant();
        Assert.Contains("clinical_rt=", cookie, StringComparison.Ordinal);
        Assert.Contains("httponly", cookie, StringComparison.Ordinal);
        Assert.Contains("secure", cookie, StringComparison.Ordinal);
        Assert.Contains("samesite=strict", cookie, StringComparison.Ordinal);
        Assert.Contains("path=/api/auth", cookie, StringComparison.Ordinal);
        Assert.Null(session!.RefreshToken);
        Assert.DoesNotContain("refreshToken", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Native_login_returns_refresh_in_the_body_and_no_cookie()
    {
        var (response, session) = await Client.LoginAsync(await NewSecretaryEmailAsync(), native: true);

        Assert.False(string.IsNullOrEmpty(session!.RefreshToken));
        Assert.Null(response.SetCookieHeader());
    }

    [Fact]
    public async Task Refresh_rotates_the_token_and_marks_the_old_one_used()
    {
        var (login, _) = await Client.LoginAsync(await NewSecretaryEmailAsync());
        var first = login.RefreshCookieFrom()!;

        var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: first);
        var second = response.RefreshCookieFrom();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(second);
        Assert.NotEqual(first, second);
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM identity.refresh_tokens WHERE token_hash = @h AND used_at IS NOT NULL", ("h", HashOf(first))));
    }

    [Fact]
    public async Task Refresh_tokens_are_stored_only_as_hash()
    {
        var (login, _) = await Client.LoginAsync(await NewSecretaryEmailAsync());
        var raw = login.RefreshCookieFrom()!;

        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM identity.refresh_tokens WHERE token_hash = @raw", ("raw", raw)));
        Assert.Equal(1L, await ScalarAsync<long>("SELECT count(*) FROM identity.refresh_tokens WHERE token_hash = @h", ("h", HashOf(raw))));
        Assert.True(raw.Length >= 43);
    }

    [Fact]
    public async Task Reusing_an_old_refresh_revokes_the_whole_family()
    {
        var (login, _) = await Client.LoginAsync(await NewSecretaryEmailAsync());
        var first = login.RefreshCookieFrom()!;
        var second = (await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: first)).RefreshCookieFrom()!;

        var reuse = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: first);
        var legit = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: second);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, legit.StatusCode);
    }

    [Fact]
    public async Task Concurrent_use_of_the_same_refresh_lets_one_win_and_revokes_the_family()
    {
        var (login, _) = await Client.LoginAsync(await NewSecretaryEmailAsync());
        var first = login.RefreshCookieFrom()!;

        var responses = await Task.WhenAll(Enumerable.Range(0, 2)
            .Select(_ => Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: first)));

        var winners = responses.Where(r => r.StatusCode == HttpStatusCode.OK).ToList();
        Assert.Single(winners);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Unauthorized);
        var next = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: winners[0].RefreshCookieFrom());
        Assert.Equal(HttpStatusCode.Unauthorized, next.StatusCode);
    }

    [Fact]
    public async Task Native_refresh_reads_the_body_and_answers_in_the_body()
    {
        var session = await Client.LoginOkAsync(await NewSecretaryEmailAsync(), native: true);

        var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, new { refreshToken = session.RefreshToken }, native: true);
        var rotated = await response.Content.ReadFromJsonAsync<SessionResponse>(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual(session.RefreshToken, rotated!.RefreshToken);
        Assert.Null(response.SetCookieHeader());
    }

    [Fact]
    public async Task Refresh_keeps_the_active_organization_and_unit()
    {
        var (login, session) = await Client.LoginAsync(await NewSecretaryEmailAsync());

        var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: login.RefreshCookieFrom());
        var refreshed = await response.Content.ReadFromJsonAsync<SessionResponse>(Ct);

        Assert.Equal(session!.OrganizationId, refreshed!.OrganizationId);
        Assert.Equal(session.UnitId, refreshed.UnitId);
    }

    [Fact]
    public async Task Refresh_slides_for_14_days_but_never_beyond_30_days_from_login()
    {
        var (login, _) = await Client.LoginAsync(await NewSecretaryEmailAsync());
        var token = login.RefreshCookieFrom()!;
        try
        {
            // 4 hops of 13 days: each is inside the sliding window, the 3rd crosses the 30 day absolute limit.
            var statuses = new List<HttpStatusCode>();
            for (var hop = 0; hop < 3; hop++)
            {
                Api.Clock.Offset += TimeSpan.FromDays(13);
                var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: token);
                statuses.Add(response.StatusCode);
                token = response.RefreshCookieFrom() ?? token;
            }

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.Unauthorized], statuses);
        }
        finally
        {
            Api.Clock.Offset = TimeSpan.Zero;
        }
    }

    [Fact]
    public async Task Idle_refresh_expires_after_14_days()
    {
        var (login, _) = await Client.LoginAsync(await NewSecretaryEmailAsync());
        try
        {
            Api.Clock.Offset = TimeSpan.FromDays(15);

            var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: login.RefreshCookieFrom());

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            Api.Clock.Offset = TimeSpan.Zero;
        }
    }

    [Fact]
    public async Task Logout_revokes_the_session_and_clears_the_cookie()
    {
        var (login, _) = await Client.LoginAsync(await NewSecretaryEmailAsync());
        var token = login.RefreshCookieFrom()!;

        var logout = await Client.SendAsync(HttpMethod.Post, "/api/auth/logout", null, cookie: token);
        var refresh = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: token);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Contains("clinical_rt=;", logout.SetCookieHeader(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Logout_all_revokes_the_sessions_of_every_device()
    {
        var email = await NewSecretaryEmailAsync();
        var (phone, phoneSession) = await Client.LoginAsync(email, native: true);
        var (web, _) = await Client.LoginAsync(email);

        var logoutAll = await Client.SendAsync(HttpMethod.Post, "/api/auth/logout-all", phoneSession!.AccessToken);

        Assert.Equal(HttpStatusCode.NoContent, logoutAll.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, cookie: web.RefreshCookieFrom())).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, new { refreshToken = phoneSession.RefreshToken }, native: true)).StatusCode);
        Assert.NotNull(phone);
    }

    [Fact]
    public async Task Logout_all_without_token_answers_401()
    {
        var response = await Client.SendAsync(HttpMethod.Post, "/api/auth/logout-all", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static string HashOf(string raw) =>
        Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(raw)));
}
