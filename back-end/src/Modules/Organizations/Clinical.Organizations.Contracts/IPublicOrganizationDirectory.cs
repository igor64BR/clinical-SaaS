namespace Clinical.Organizations.Contracts;

/// <summary>Public address and contact of an active unit. No internal or sensitive field.</summary>
public sealed record PublicUnit(
    Guid Id,
    string Name,
    string Street,
    string Number,
    string? Complement,
    string District,
    string City,
    string State,
    string Cep,
    string? Phone,
    string? WhatsApp);

/// <summary>Organization as shown on its public page.</summary>
public sealed record PublicOrganization(Guid TenantId, string Name, string Slug, IReadOnlyList<PublicUnit> Units);

/// <summary>Anonymous read of the public page data of an organization, by slug.</summary>
public interface IPublicOrganizationDirectory
{
    /// <summary>Active organization with its active units. Null when the slug is unknown or the organization is suspended.</summary>
    Task<PublicOrganization?> FindBySlugAsync(string slug, CancellationToken cancellationToken);
}
