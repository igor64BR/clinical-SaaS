using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Clinical.Identity.Endpoints;

public sealed record LoginRequest([property: Required] string Email, [property: Required] string Password);

public sealed record RefreshRequest(string? RefreshToken);

public sealed record SelectOrganizationRequest(Guid OrganizationId);

public sealed record SwitchUnitRequest(Guid UnitId);

public sealed record OrganizationDto(Guid Id, string Name, string Slug);

/// <summary>Session answer. <c>refreshToken</c> is present only for native clients; web gets it in the cookie.</summary>
public sealed record SessionResponse(
    string AccessToken,
    int ExpiresInSeconds,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RefreshToken,
    Guid? OrganizationId,
    Guid? UnitId,
    IReadOnlyList<OrganizationDto> Organizations);

public sealed record UserDto(Guid Id, string Name, string Email);

public sealed record ContextUnitDto(Guid Id, string Name, bool IsActive);

public sealed record MeContextResponse(
    UserDto User,
    OrganizationDto? Organization,
    ContextUnitDto? ActiveUnit,
    IReadOnlyList<ContextUnitDto> Units,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    AccountKind AccountKind);

[JsonConverter(typeof(JsonStringEnumConverter<AccountKind>))]
public enum AccountKind
{
    [JsonStringEnumMemberName("patient")]
    Patient,

    [JsonStringEnumMemberName("team")]
    Team,

    [JsonStringEnumMemberName("platform")]
    Platform,
}
