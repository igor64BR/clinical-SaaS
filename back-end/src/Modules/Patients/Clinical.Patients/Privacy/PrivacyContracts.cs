namespace Clinical.Patients.Privacy;

public sealed record AccountLinkRequest(string? Email);

/// <summary>State of the link of a patient record. <c>Status</c> is <c>none</c>, <c>pending</c> (waiting for the account) or <c>active</c>.</summary>
public sealed record AccountLinkResponse(Guid PatientId, string Status, DateTimeOffset? ExpiresAt);

public sealed record AccountLinkConfirmRequest(string? Token);

/// <summary>Link confirmed by the account. The session must be refreshed to act in the organization (<c>privacy.self</c>).</summary>
public sealed record AccountLinkConfirmResponse(Guid PatientId, Guid OrganizationId);

public sealed record DependentResponse(Guid PatientId, string Name);

/// <summary>State of the privacy rights of one patient. <c>ConsentRequired</c> is true until the current versions are accepted.</summary>
public sealed record PrivacyStatusResponse(
    Guid PatientId,
    string PatientName,
    bool ConsentRequired,
    string TermsVersion,
    string PolicyVersion,
    IReadOnlyList<DependentResponse> Dependents);

public sealed record ConsentRequest(string? Document, string? Version);

public sealed record ConsentResponse(Guid Id, string Document, string Version, string Purpose, string LegalBasis, DateTimeOffset AcceptedAt, string Channel);

public sealed record OpenRequestRequest(string? Type, string? Details);

/// <summary>A data subject request. Staff sees the status of the export file, never its content.</summary>
public sealed record PrivacyRequestResponse(
    Guid Id,
    Guid PatientId,
    string PatientName,
    string Type,
    string Status,
    string? Details,
    DateTimeOffset OpenedAt,
    DateTimeOffset DueAt,
    DateTimeOffset? ResolvedAt,
    string? Response,
    string? LegalBasis,
    Guid? ExportId,
    DateTimeOffset? ExportExpiresAt);

public sealed record PrivacyRequestPage(int Page, int PageSize, int Total, IReadOnlyList<PrivacyRequestResponse> Items);

public sealed record ResolveRequestRequest(string? Response, bool? Confirm);

public sealed record RejectRequestRequest(string? Response);

/// <summary>One access to the data of the subject. No clinical content, only who, where, when and which kind of data.</summary>
public sealed record AccessLogItem(
    DateTimeOffset OccurredAt,
    Guid? UnitId,
    string? UnitName,
    string? Role,
    string? ProfessionalName,
    string Kind,
    string Resource,
    string Action);

public sealed record AccessLogPage(int Page, int PageSize, int Total, IReadOnlyList<AccessLogItem> Items);
