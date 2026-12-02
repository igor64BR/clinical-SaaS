namespace Clinical.Identity.Authentication;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    /// <summary>HS256 key (at least 32 bytes). Comes from configuration or Key Vault, never from the repository in production.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public string Issuer { get; set; } = "clinical-api";

    public string Audience { get; set; } = "clinical-app";

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshSlidingDays { get; set; } = 14;

    public int RefreshAbsoluteDays { get; set; } = 30;
}
