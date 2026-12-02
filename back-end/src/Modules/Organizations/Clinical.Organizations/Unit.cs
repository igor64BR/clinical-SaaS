using Clinical.SharedKernel.Persistence;

namespace Clinical.Organizations;

/// <summary>Clinic unit (branch) of a tenant.</summary>
public sealed class Unit : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
