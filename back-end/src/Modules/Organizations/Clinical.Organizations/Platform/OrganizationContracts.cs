namespace Clinical.Organizations.Platform;

public sealed record CreateOrganizationRequest(string? LegalName, string? Name, string? Cnpj, string? Slug, string? AdminEmail);

public sealed record CreatedOrganizationResponse(
    Guid Id,
    string Name,
    string LegalName,
    string Cnpj,
    string Slug,
    string Status,
    string AdminEmail,
    DateTimeOffset InviteExpiresAt);

public sealed record SuspensionRequest(string? Reason);
