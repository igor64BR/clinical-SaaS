namespace Clinical.Identity.Contracts;

/// <summary>Access of the current request user, read from the database (no cache).</summary>
public interface IUserAccess
{
    /// <summary>Permissions of the user in the active unit of the token. Empty without tenant or unit.</summary>
    Task<IReadOnlySet<string>> GetPermissionsAsync(CancellationToken cancellationToken);

    /// <summary>Units of the active tenant where the user has a membership.</summary>
    Task<IReadOnlyCollection<Guid>> GetAccessibleUnitIdsAsync(CancellationToken cancellationToken);
}
