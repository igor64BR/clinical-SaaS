using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Clinical.Identity.Authentication;

internal sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAt);

/// <summary>Issues the 15 minute HS256 access token with <c>sub</c>, <c>tid</c>, <c>uid</c>, <c>sid</c> and <c>jti</c> only.</summary>
internal sealed class AccessTokenIssuer(IOptions<JwtOptions> options, TimeProvider clock)
{
    public static SymmetricSecurityKey KeyFrom(JwtOptions jwt)
    {
        var bytes = Encoding.UTF8.GetBytes(jwt.SigningKey);
        return bytes.Length >= 32
            ? new SymmetricSecurityKey(bytes)
            : throw new InvalidOperationException("Jwt:SigningKey must have at least 32 bytes.");
    }

    public IssuedAccessToken Issue(Guid userId, Guid sessionId, Guid? tenantId, Guid? unitId)
    {
        var jwt = options.Value;
        var now = clock.GetUtcNow();
        var expires = now.AddMinutes(jwt.AccessTokenMinutes);
        var claims = new Dictionary<string, object>
        {
            [TokenClaims.Subject] = userId.ToString(),
            [TokenClaims.Session] = sessionId.ToString(),
            [TokenClaims.TokenId] = Guid.NewGuid().ToString(),
        };
        if (tenantId is not null)
        {
            claims[TokenClaims.Tenant] = tenantId.Value.ToString();
        }

        if (unitId is not null)
        {
            claims[TokenClaims.Unit] = unitId.Value.ToString();
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            NotBefore = now.UtcDateTime,
            IssuedAt = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            Claims = claims,
            SigningCredentials = new SigningCredentials(KeyFrom(jwt), SecurityAlgorithms.HmacSha256),
        };
        return new IssuedAccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}
