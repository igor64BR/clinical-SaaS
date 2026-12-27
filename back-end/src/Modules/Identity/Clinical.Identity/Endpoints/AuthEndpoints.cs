using Clinical.Audit.Contracts;
using Clinical.Identity.Authentication;
using Clinical.Identity.Authorization;
using Clinical.Identity.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace Clinical.Identity.Endpoints;

public static class AuthEndpointNames
{
    public const string LoginLimit = "login";
    public const string RefreshLimit = "refresh";
    public const string ForgotLimit = "password-forgot";
    public const string ResetLimit = "password-reset";
    public const string InvitationAcceptLimit = "invitation-accept";
}

internal static class AuthEndpoints
{
    public const string RefreshCookie = "clinical_rt";
    public const string ClientHeader = "X-Client";
    public const string NativeClient = "native";
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthEndpointNames.LoginLimit)
            .Produces<SessionResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/refresh", RefreshAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthEndpointNames.RefreshLimit)
            .Accepts<RefreshRequest>(isOptional: true, "application/json")
            .Produces<SessionResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/logout", LogoutAsync)
            .AllowAnonymous()
            .Accepts<RefreshRequest>(isOptional: true, "application/json")
            .Produces(StatusCodes.Status204NoContent);

        group.MapPost("/logout-all", LogoutAllAsync)
            .RequirePermission(Permissions.Authenticated)
            .AllowWithoutTenant()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/select-organization", SelectOrganizationAsync)
            .RequirePermission(Permissions.Authenticated)
            .AllowWithoutTenant()
            .Produces<SessionResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/switch-unit", SwitchUnitAsync)
            .RequirePermission(Permissions.Authenticated)
            .Produces<SessionResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return routes;
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        HttpContext http,
        SessionService sessions,
        IOptions<JwtOptions> jwt,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["email"] = string.IsNullOrWhiteSpace(request.Email) ? ["Email is required."] : [],
                ["password"] = string.IsNullOrEmpty(request.Password) ? ["Password is required."] : [],
            }.Where(pair => pair.Value.Length > 0).ToDictionary());
        }

        var session = await sessions.LoginAsync(request.Email.Trim(), request.Password, cancellationToken);
        return session is null ? InvalidCredentials() : Respond(http, session, jwt.Value);
    }

    private static async Task<IResult> RefreshAsync(
        HttpContext http,
        SessionService sessions,
        IOptions<JwtOptions> jwt,
        CancellationToken cancellationToken)
    {
        var raw = await ReadRefreshTokenAsync(http, cancellationToken);
        if (raw is null)
        {
            return InvalidCredentials();
        }

        var session = await sessions.RefreshAsync(raw, cancellationToken);
        if (session is null)
        {
            ClearCookie(http);
            return InvalidCredentials();
        }

        return Respond(http, session, jwt.Value);
    }

    private static async Task<IResult> LogoutAsync(HttpContext http, SessionService sessions, CancellationToken cancellationToken)
    {
        if (await ReadRefreshTokenAsync(http, cancellationToken) is { } raw)
        {
            await sessions.LogoutAsync(raw, cancellationToken);
        }

        ClearCookie(http);
        return Results.NoContent();
    }

    private static async Task<IResult> LogoutAllAsync(HttpContext http, SessionService sessions, CancellationToken cancellationToken)
    {
        await sessions.LogoutAllAsync(http.User.UserId()!.Value, cancellationToken);
        ClearCookie(http);
        return Results.NoContent();
    }

    private static async Task<IResult> SelectOrganizationAsync(
        SelectOrganizationRequest request,
        HttpContext http,
        SessionService sessions,
        IAccessDeniedRecorder recorder,
        IOptions<JwtOptions> jwt,
        CancellationToken cancellationToken)
    {
        var (outcome, session) = await sessions.SelectOrganizationAsync(
            http.User.UserId()!.Value,
            http.User.SessionId() ?? Guid.Empty,
            request.OrganizationId,
            cancellationToken);
        return await AnswerSwitchAsync(http, outcome, session, "auth.select-organization", recorder, jwt.Value, cancellationToken);
    }

    private static async Task<IResult> SwitchUnitAsync(
        SwitchUnitRequest request,
        HttpContext http,
        SessionService sessions,
        IAccessDeniedRecorder recorder,
        IOptions<JwtOptions> jwt,
        CancellationToken cancellationToken)
    {
        var (outcome, session) = await sessions.SwitchUnitAsync(
            http.User.UserId()!.Value,
            http.User.SessionId() ?? Guid.Empty,
            http.User.TenantId()!.Value,
            request.UnitId,
            cancellationToken);
        return await AnswerSwitchAsync(http, outcome, session, "auth.switch-unit", recorder, jwt.Value, cancellationToken);
    }

    private static async Task<IResult> AnswerSwitchAsync(
        HttpContext http,
        SwitchOutcome outcome,
        SessionResult? session,
        string permission,
        IAccessDeniedRecorder recorder,
        JwtOptions jwt,
        CancellationToken cancellationToken)
    {
        switch (outcome)
        {
            case SwitchOutcome.Switched:
                return Respond(http, session!, jwt);
            case SwitchOutcome.SessionEnded:
                ClearCookie(http);
                return InvalidCredentials();
            default:
                await recorder.RecordAsync(http.ToDeniedEntry(permission), cancellationToken);
                return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
        }
    }

    private static bool IsNative(HttpContext http) =>
        string.Equals(http.Request.Headers[ClientHeader], NativeClient, StringComparison.OrdinalIgnoreCase);

    private static async Task<string?> ReadRefreshTokenAsync(HttpContext http, CancellationToken cancellationToken)
    {
        if (!IsNative(http))
        {
            return http.Request.Cookies[RefreshCookie];
        }

        if (http.Request.ContentLength is null or 0)
        {
            return null;
        }

        var body = await http.Request.ReadFromJsonAsync<RefreshRequest>(cancellationToken);
        return body?.RefreshToken;
    }

    private static IResult Respond(HttpContext http, SessionResult session, JwtOptions jwt)
    {
        var native = IsNative(http);
        if (!native)
        {
            http.Response.Cookies.Append(RefreshCookie, session.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = "/api/auth",
                MaxAge = TimeSpan.FromDays(jwt.RefreshSlidingDays),
            });
        }

        http.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new SessionResponse(
            session.AccessToken,
            jwt.AccessTokenMinutes * 60,
            native ? session.RefreshToken : null,
            session.TenantId,
            session.UnitId,
            [.. session.Organizations.Select(o => new OrganizationDto(o.Id, o.Name, o.Slug))]));
    }

    private static void ClearCookie(HttpContext http) =>
        http.Response.Cookies.Delete(RefreshCookie, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth",
        });

    private static ProblemHttpResult InvalidCredentials() =>
        TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid credentials");
}
