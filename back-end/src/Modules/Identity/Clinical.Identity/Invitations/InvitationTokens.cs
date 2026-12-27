using System.Security.Cryptography;
using System.Text;

namespace Clinical.Identity.Invitations;

/// <summary>Wire token: <c>base64url(tenant id).base64url(32 random bytes)</c>. The prefix only says where to look; the hash covers all of it.</summary>
public static class InvitationTokens
{
    public static string New(Guid tenantId) => Build(tenantId, RandomNumberGenerator.GetBytes(32));

    /// <summary>Token from a given secret. Real invitations use <see cref="New"/>; the dev seed uses fixed secrets so they can be tried by hand.</summary>
    public static string Build(Guid tenantId, byte[] secret) => $"{Base64Url(tenantId.ToByteArray())}.{Base64Url(secret)}";

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static Guid? TenantOf(string token)
    {
        var dot = token.IndexOf('.', StringComparison.Ordinal);
        if (dot != 22 || token.Length > 200)
        {
            return null;
        }

        try
        {
            var bytes = Convert.FromBase64String(token[..dot].Replace('-', '+').Replace('_', '/') + "==");
            return bytes.Length == 16 ? new Guid(bytes) : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
