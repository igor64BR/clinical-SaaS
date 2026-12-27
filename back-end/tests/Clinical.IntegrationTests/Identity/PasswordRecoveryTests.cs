using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Clinical.IntegrationTests.Support;

namespace Clinical.IntegrationTests.Identity;

/// <summary>RF-IAM-04: password recovery by single-use link.</summary>
[Collection(ApiTestGroup.Name)]
public sealed partial class PasswordRecoveryTests(ApiFixture api) : ApiTestBase(api)
{
    private const string NewPassword = "Brand-new-pass-9";

    [GeneratedRegex("token=([^\\s\"&]+)")]
    private static partial Regex TokenPattern();

    private static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private Task<HttpResponseMessage> ForgotAsync(string email) =>
        Client.SendAsync(HttpMethod.Post, "/api/auth/password/forgot", null, new { email });

    private Task<HttpResponseMessage> ResetAsync(string token, string password = NewPassword) =>
        Client.SendAsync(HttpMethod.Post, "/api/auth/password/reset", null, new { token, newPassword = password });

    /// <summary>The worker sends in the background: wait for the mail like a user would.</summary>
    private async Task<string> MailedTokenAsync(string email, int expectedCount = 1)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var mails = Api.Emails.To(email);
            if (mails.Count >= expectedCount)
            {
                return Uri.UnescapeDataString(TokenPattern().Match(mails[^1].Text).Groups[1].Value);
            }

            await Task.Delay(100, Ct);
        }

        throw new TimeoutException("Reset e-mail was not sent.");
    }

    private static async Task<string> ProblemOf(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(Ct);
        return $"{problem!.Status}|{problem.Title}|{problem.Detail}";
    }

    private async Task<(string Email, string Token)> RequestAsync()
    {
        var (_, email) = await NewUserAsync();
        Assert.Equal(HttpStatusCode.Accepted, (await ForgotAsync(email)).StatusCode);
        return (email, await MailedTokenAsync(email));
    }

    [Fact]
    public async Task Unknown_and_known_addresses_get_the_same_answer_and_only_the_known_one_gets_mail()
    {
        var (_, known) = await NewUserAsync();
        var unknown = $"nobody-{Guid.NewGuid()}@example.test";

        var a = await ForgotAsync(known);
        var b = await ForgotAsync(unknown);

        Assert.Equal(HttpStatusCode.Accepted, a.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, b.StatusCode);
        Assert.Equal(await a.Content.ReadAsStringAsync(Ct), await b.Content.ReadAsStringAsync(Ct));
        Assert.Equal(a.Content.Headers.ContentType?.ToString(), b.Content.Headers.ContentType?.ToString());
        await MailedTokenAsync(known);
        await Task.Delay(500, Ct);
        Assert.Empty(Api.Emails.To(unknown));
    }

    [Fact]
    public async Task Malformed_address_is_a_validation_error()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await ForgotAsync("not-an-email")).StatusCode);
    }

    [Fact]
    public async Task Token_is_stored_only_as_a_hash_with_30_minutes_of_life()
    {
        var (email, token) = await RequestAsync();

        var row = await ScalarAsync<string>(
            "SELECT t.token_hash || '|' || round(extract(epoch FROM (t.expires_at - t.created_at)) / 60)::text FROM identity.password_reset_tokens t JOIN identity.users u ON u.id = t.user_id WHERE u.email = @e AND t.used_at IS NULL",
            ("e", email));
        Assert.Equal($"{Hash(token)}|30", row);
        Assert.Equal(0L, await ScalarAsync<long>("SELECT count(*) FROM identity.password_reset_tokens WHERE token_hash = @t", ("t", token)));
    }

    [Fact]
    public async Task Reset_changes_the_password_spends_the_token_and_revokes_every_session()
    {
        var (email, token) = await RequestAsync();
        var first = await Client.LoginOkAsync(email, native: true);
        var second = await Client.LoginOkAsync(email, native: true);

        var response = await ResetAsync(token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.LoginAsync(email)).Response.StatusCode);
        var (login, _) = await Client.LoginAsync(email, NewPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        foreach (var session in new[] { first, second })
        {
            var refresh = await Client.SendAsync(HttpMethod.Post, "/api/auth/refresh", null, new { refreshToken = session.RefreshToken }, native: true);
            Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        }
    }

    [Fact]
    public async Task Reset_clears_a_lockout()
    {
        var (email, token) = await RequestAsync();
        for (var i = 0; i < 5; i++)
        {
            await Client.LoginAsync(email, "wrong-password-0");
        }

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(token)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Client.LoginAsync(email, NewPassword)).Response.StatusCode);
    }

    [Fact]
    public async Task A_spent_token_is_a_generic_400_and_the_password_stays()
    {
        var (email, token) = await RequestAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(token)).StatusCode);

        var again = await ResetAsync(token, "Another-pass-77");

        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client.LoginAsync(email, NewPassword)).Response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.LoginAsync(email, "Another-pass-77")).Response.StatusCode);
    }

    [Fact]
    public async Task Expired_and_unknown_tokens_get_the_same_400()
    {
        var (email, token) = await RequestAsync();
        await ScalarAsync<long>(
            "WITH u AS (UPDATE identity.password_reset_tokens SET expires_at = now() - interval '1 minute' WHERE token_hash = @h RETURNING 1) SELECT count(*) FROM u",
            ("h", Hash(token)));

        var expired = await ResetAsync(token);
        var unknown = await ResetAsync("this-token-never-existed");

        Assert.Equal(HttpStatusCode.BadRequest, expired.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(await ProblemOf(expired), await ProblemOf(unknown));
        Assert.Equal(HttpStatusCode.OK, (await Client.LoginAsync(email)).Response.StatusCode);
    }

    [Fact]
    public async Task Weak_password_is_rejected_without_spending_the_token()
    {
        var (email, token) = await RequestAsync();

        var weak = await ResetAsync(token, "short");

        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Contains("newPassword", await weak.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, (await Client.LoginAsync(email)).Response.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(token)).StatusCode);
    }

    [Fact]
    public async Task A_new_request_kills_the_previous_token()
    {
        var (email, first) = await RequestAsync();
        Assert.Equal(HttpStatusCode.Accepted, (await ForgotAsync(email)).StatusCode);
        var second = await MailedTokenAsync(email, expectedCount: 2);

        Assert.NotEqual(first, second);
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(first)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(second)).StatusCode);
    }

    [Fact]
    public async Task Forgot_is_limited_per_ip()
    {
        using var limited = new TightLimitsApiFactory(Api);
        using var client = limited.CreateClient();
        var (_, email) = await NewUserAsync();

        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync("/api/auth/password/forgot", new { email }, Ct)).StatusCode);
        }

        var third = await client.PostAsJsonAsync("/api/auth/password/forgot", new { email }, Ct);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }

    [Fact]
    public async Task Per_address_limit_is_silent_and_neutral()
    {
        using var limited = new TightLimitsApiFactory(Api);
        var (_, email) = await NewUserAsync();
        var other = $"other-{Guid.NewGuid()}@example.test";
        using var first = limited.CreateClient();
        first.DefaultRequestHeaders.Add(ApiFixture.RemoteIpHeader, "10.1.1.1");
        using var second = limited.CreateClient();
        second.DefaultRequestHeaders.Add(ApiFixture.RemoteIpHeader, "10.1.1.2");
        using var third = limited.CreateClient();
        third.DefaultRequestHeaders.Add(ApiFixture.RemoteIpHeader, "10.1.1.3");

        // Three different IPs, same address: the address limit (2) drops the third, and the answer is still 202.
        foreach (var client in new[] { first, second, third })
        {
            Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync("/api/auth/password/forgot", new { email }, Ct)).StatusCode);
        }

        await MailedTokenAsync(email, expectedCount: 2);
        await Task.Delay(500, Ct);
        Assert.Equal(2, Api.Emails.To(email).Count);
        Assert.Equal(HttpStatusCode.Accepted, (await first.PostAsJsonAsync("/api/auth/password/forgot", new { email = other }, Ct)).StatusCode);
    }

    [Fact]
    public async Task Reset_is_limited_per_ip()
    {
        using var limited = new TightLimitsApiFactory(Api);
        using var client = limited.CreateClient();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/password/reset", new { token = "x", newPassword = NewPassword }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/password/reset", new { token = "x", newPassword = NewPassword }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync("/api/auth/password/reset", new { token = "x", newPassword = NewPassword }, Ct)).StatusCode);
    }
}
