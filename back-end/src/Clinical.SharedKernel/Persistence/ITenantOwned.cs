namespace Clinical.SharedKernel.Persistence;

/// <summary>Entity stored with a <c>tenant_id</c> column, protected by RLS and a global query filter.</summary>
public interface ITenantOwned
{
    Guid TenantId { get; set; }
}
