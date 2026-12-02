using System.Net.Http.Headers;
using System.Net.Http.Json;
using Clinical.Identity.Endpoints;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Clinical.IntegrationTests.Support;

public static class ApiClientExtensions
{
    public const string RefreshCookieName = "clinical_rt";

    public static async Task<(HttpResponseMessage Response, SessionResponse? Session)> LoginAsync(
        this HttpClient client,
        string email,
        string password = IdentityTestData.Password,
        bool native = false)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(new { email, password }) };
        if (native)
        {
            request.Headers.Add("X-Client", "native");
        }

        var response = await client.SendAsync(request);
        var session = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<SessionResponse>() : null;
        return (response, session);
    }

    public static async Task<SessionResponse> LoginOkAsync(this HttpClient client, string email, bool native = false)
    {
        var (response, session) = await client.LoginAsync(email, native: native);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        return session!;
    }

    public static async Task<HttpResponseMessage> SendAsync(
        this HttpClient client,
        HttpMethod method,
        string url,
        string? accessToken,
        object? body = null,
        bool native = false,
        string? cookie = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (native)
        {
            request.Headers.Add("X-Client", "native");
        }

        if (cookie is not null)
        {
            request.Headers.Add("Cookie", $"{RefreshCookieName}={cookie}");
        }

        return await client.SendAsync(request);
    }

    public static string? RefreshCookieFrom(this HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.Select(v => v.Split(';')[0]).Where(v => v.StartsWith(RefreshCookieName + "=", StringComparison.Ordinal))
                .Select(v => v[(RefreshCookieName.Length + 1)..]).FirstOrDefault(v => v.Length > 0)
            : null;

    public static string? SetCookieHeader(this HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values) ? string.Join("|", values) : null;

    public static JsonWebToken Jwt(this SessionResponse session) => new JsonWebTokenHandler().ReadJsonWebToken(session.AccessToken);

    public static string? Claim(this JsonWebToken token, string type) => token.Claims.FirstOrDefault(c => c.Type == type)?.Value;
}
