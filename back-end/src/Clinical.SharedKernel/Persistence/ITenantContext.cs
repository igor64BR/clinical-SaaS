namespace Clinical.SharedKernel.Persistence;

/// <summary>Tenant of the current scope. Never filled from a free client parameter.</summary>
public interface ITenantContext
{
    Guid? TenantId { get; }

    bool IsPlatform { get; }
}
