using System.ComponentModel.DataAnnotations;

namespace Clinical.Identity.Invitations;

/// <summary><c>role</c> is <c>secretary</c>, <c>clinician</c> or <c>admin</c>.</summary>
public sealed record CreateInvitationRequest([property: Required] string Email, [property: Required] string Role, Guid UnitId);

/// <summary><c>status</c> is <c>pending</c>, <c>accepted</c>, <c>revoked</c> or <c>expired</c> (expired is computed).</summary>
public sealed record InvitationResponse(
    Guid Id,
    string Email,
    string Role,
    Guid UnitId,
    string UnitName,
    string Status,
    DateTimeOffset ExpiresAt,
    DateTimeOffset CreatedAt);

public sealed record InvitationPreviewResponse(string OrganizationName, string UnitName, string Role, string MaskedEmail, bool AccountExists);

/// <summary><c>name</c> and <c>password</c> are required only when the invited address has no account yet.</summary>
public sealed record AcceptInvitationRequest([property: Required] string Token, string? Name, string? Password);

public sealed record AcceptInvitationResponse(bool AccountCreated);
