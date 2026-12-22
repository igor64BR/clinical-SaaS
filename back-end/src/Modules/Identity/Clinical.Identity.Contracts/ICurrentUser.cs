namespace Clinical.Identity.Contracts;

/// <summary>Identity of the caller, read from the validated token only. Null members mean no token or no active unit.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }

    Guid? TenantId { get; }

    Guid? UnitId { get; }
}
