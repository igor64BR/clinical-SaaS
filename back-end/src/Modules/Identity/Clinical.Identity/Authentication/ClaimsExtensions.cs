using System.Security.Claims;

namespace Clinical.Identity;

/// <summary>Claim names of the access token. Only these five exist; permissions never travel in the token.</summary>
internal static class TokenClaims
{
    public const string Subject = "sub";
    public const string Tenant = "tid";
    public const string Unit = "uid";
    public const string Session = "sid";
    public const string TokenId = "jti";
}

internal static class ClaimsExtensions
{
    public static Guid? UserId(this ClaimsPrincipal user) => user.GuidClaim(TokenClaims.Subject);

    public static Guid? TenantId(this ClaimsPrincipal user) => user.GuidClaim(TokenClaims.Tenant);

    public static Guid? UnitId(this ClaimsPrincipal user) => user.GuidClaim(TokenClaims.Unit);

    public static Guid? SessionId(this ClaimsPrincipal user) => user.GuidClaim(TokenClaims.Session);

    private static Guid? GuidClaim(this ClaimsPrincipal user, string type) =>
        Guid.TryParse(user.FindFirst(type)?.Value, out var value) ? value : null;
}
