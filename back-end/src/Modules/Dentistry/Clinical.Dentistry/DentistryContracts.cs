namespace Clinical.Dentistry;

public sealed record LegendResponse(
    IReadOnlyList<string> Conditions,
    IReadOnlyList<string> WholeToothOnly,
    IReadOnlyList<string> Faces,
    IReadOnlyList<int> PermanentTeeth,
    IReadOnlyList<int> DeciduousTeeth,
    bool IsProvisional);

public sealed record ProcedureCreateRequest(string? Code, string? Name, decimal? DefaultPrice, Guid? ServiceId);

public sealed record ProcedureUpdateRequest(string? Name, decimal? DefaultPrice, Guid? ServiceId, bool? Active);

public sealed record ProcedureResponse(Guid Id, string Code, string Name, decimal DefaultPrice, Guid? ServiceId, bool Active);

/// <summary>One mark of a batch. A condition carries <c>Code</c> of the legend; a procedure carries <c>ProcedureId</c> and <c>Status</c> <c>done</c>.</summary>
public sealed record EntryItemRequest(int? Tooth, IReadOnlyList<string>? Faces, string? Kind, string? Code, Guid? ProcedureId, string? Status);

public sealed record EntryBatchRequest(Guid? EvolutionId, IReadOnlyList<EntryItemRequest>? Items);

public sealed record VoidRequest(string? Reason);

public sealed record EntryResponse(
    Guid Id,
    int Tooth,
    IReadOnlyList<string> Faces,
    string Kind,
    string Code,
    string? Status,
    Guid? ProcedureId,
    Guid EvolutionId,
    Guid AuthorUserId,
    string AuthorName,
    DateTimeOffset RecordedAt,
    Guid? VoidsEntryId,
    string? VoidReason,
    bool Voided);

public sealed record ToothResponse(int Tooth, IReadOnlyList<EntryResponse> Marks);

/// <summary>Teeth of the dentition that carry at least one mark, as of <c>At</c>.</summary>
public sealed record OdontogramResponse(DateTimeOffset At, string Dentition, IReadOnlyList<ToothResponse> Teeth);

public sealed record ToothHistoryResponse(int Tooth, IReadOnlyList<EntryResponse> Entries);
