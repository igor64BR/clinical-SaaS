namespace Clinical.Identity.Contracts;

/// <summary>Account lookup for other modules. Answers carry the account id only.</summary>
public interface IAccountDirectory
{
    /// <summary>Id of the account whose verified e-mail equals the given one (case insensitive). Null when none or not verified.</summary>
    Task<Guid?> FindIdByVerifiedEmailAsync(string email, CancellationToken cancellationToken);
}
