using System.ComponentModel.DataAnnotations;

namespace Clinical.Identity.ProfessionalRegistries;

/// <summary><c>number</c> is digits only; <c>uf</c> is a Brazilian state code (two letters). The council is always <c>CRO</c> for now.</summary>
public sealed record SaveProfessionalRegistryRequest([property: Required] string Number, [property: Required] string Uf);

/// <summary>
/// A clinician of the active unit with the registry state. <c>status</c> is <c>pending</c>, <c>active</c> or <c>inactive</c>;
/// a clinician without a row is <c>pending</c> with empty number and UF. Never carries clinical data.
/// </summary>
public sealed record ProfessionalRegistryMemberResponse(
    Guid UserId,
    string FullName,
    string Role,
    string Council,
    string? Number,
    string? Uf,
    string Status,
    DateTimeOffset? ValidatedAt,
    DateTimeOffset? InactivatedAt,
    DateTimeOffset? UpdatedAt);
