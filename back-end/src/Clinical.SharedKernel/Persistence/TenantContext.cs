namespace Clinical.SharedKernel.Persistence;

/// <summary>Mutable per-scope holder, filled by trusted code only (middleware, seed, tests).</summary>
public sealed class TenantContext : ITenantContext
{
    public Guid? TenantId { get; set; }

    public Guid? UserId { get; set; }

    public bool IsPlatform { get; set; }
}
