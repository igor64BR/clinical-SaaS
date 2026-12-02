namespace Clinical.SharedKernel.Persistence;

/// <summary>Tenant of the current scope. Never filled from a free client parameter.</summary>
public interface ITenantContext
{
    Guid? TenantId { get; }

    /// <summary>Authenticated user of the scope. Feeds <c>app.user_id</c> for self-read RLS policies.</summary>
    Guid? UserId { get; }

    bool IsPlatform { get; }
}
