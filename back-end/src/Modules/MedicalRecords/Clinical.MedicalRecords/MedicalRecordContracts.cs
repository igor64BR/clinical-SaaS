using System.Text.Json;

namespace Clinical.MedicalRecords;

public sealed record AnamnesisRequest(JsonElement Answers, string? AlertNote);

public sealed record EvolutionRequest(string? Text, Guid? AppointmentId, JsonElement? SpecialtyPayload);

public sealed record AddendumRequest(string? Reason, string? Text);

/// <summary>Alert shown at the top of the record. <c>Source</c> is <c>anamnesis</c> or <c>free-text</c>; <c>Key</c> is the template field key.</summary>
public sealed record ClinicalAlert(string Source, string Key, string? Value);

public sealed record AnamnesisVersionResponse(
    Guid Id,
    int Version,
    string TemplateSpecialty,
    string TemplateVersion,
    JsonElement Answers,
    string? AlertNote,
    Guid AuthorUserId,
    Guid UnitId,
    DateTimeOffset CreatedAt);

public sealed record AddendumResponse(Guid Id, string Reason, string Text, Guid AuthorUserId, string AuthorName, Guid UnitId, DateTimeOffset CreatedAt);

public sealed record EvolutionResponse(
    Guid Id,
    string Text,
    Guid? AppointmentId,
    JsonElement? SpecialtyPayload,
    Guid AuthorUserId,
    string AuthorName,
    Guid UnitId,
    DateTimeOffset CreatedAt,
    IReadOnlyList<AddendumResponse> Addenda);

public sealed record EvolutionPage(IReadOnlyList<EvolutionResponse> Items, int Page, int PageSize, int Total);

/// <summary><c>Id</c> is null while the patient has no record yet (it is created on the first clinical write).</summary>
public sealed record MedicalRecordResponse(
    Guid? Id,
    Guid PatientId,
    string PatientName,
    IReadOnlyList<ClinicalAlert> Alerts,
    AnamnesisVersionResponse? Anamnesis,
    EvolutionPage Evolutions);

public sealed record AnamnesisFieldResponse(string Key, string Type, bool Required, bool IsAlert, IReadOnlyList<string> Options);

public sealed record AnamnesisTemplateResponse(string Specialty, string Version, bool IsProvisional, IReadOnlyList<AnamnesisFieldResponse> Fields);
