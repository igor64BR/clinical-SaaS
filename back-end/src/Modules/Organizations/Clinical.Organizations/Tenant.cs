namespace Clinical.Organizations;

/// <summary>Clinic organization. Global record: no <c>tenant_id</c>, no RLS.</summary>
public sealed class Tenant
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
