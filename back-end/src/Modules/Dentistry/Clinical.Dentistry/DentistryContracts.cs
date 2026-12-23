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

/// <summary>One mark of a batch. A condition carries <c>Code</c> of the legend; a procedure carries <c>ProcedureId</c> and <c>Status</c> <c>done</c>, and may carry the pending <c>PlanItemId</c> of the active plan it completes.</summary>
public sealed record EntryItemRequest(int? Tooth, IReadOnlyList<string>? Faces, string? Kind, string? Code, Guid? ProcedureId, string? Status, Guid? PlanItemId = null);

public sealed record EntryBatchRequest(Guid? EvolutionId, IReadOnlyList<EntryItemRequest>? Items);

/// <summary>Server-side draft of the pending marks of an author on a patient. No evolution text.</summary>
public sealed record DraftRequest(IReadOnlyList<EntryItemRequest>? Items);

public sealed record DraftResponse(IReadOnlyList<EntryItemRequest> Items, int Version, DateTimeOffset UpdatedAt);

public sealed record VoidRequest(string? Reason);

public sealed record EntryResponse(
    Guid Id,
    int Tooth,
    IReadOnlyList<string> Faces,
    string Kind,
    string Code,
    string? Status,
    Guid? ProcedureId,
    Guid? PlanItemId,
    Guid EvolutionId,
    Guid AuthorUserId,
    string AuthorName,
    DateTimeOffset RecordedAt,
    Guid? VoidsEntryId,
    string? VoidReason,
    bool Voided);

public sealed record ToothResponse(int Tooth, IReadOnlyList<EntryResponse> Marks);

/// <summary>Pending item of the active plan, shown as <c>planned</c> (a projection: no ledger entry exists for it).</summary>
public sealed record PlannedMark(Guid PlanItemId, int Tooth, IReadOnlyList<string> Faces, Guid ProcedureId, string Code);

/// <summary>Teeth of the dentition that carry at least one mark, as of <c>At</c>. <c>Planned</c> is the live plan and is empty when <c>at</c> is given.</summary>
public sealed record OdontogramResponse(DateTimeOffset At, string Dentition, IReadOnlyList<ToothResponse> Teeth, IReadOnlyList<PlannedMark> Planned);

public sealed record ToothHistoryResponse(int Tooth, IReadOnlyList<EntryResponse> Entries);

public sealed record PlanItemRequest(Guid? ProcedureId, int? Tooth, IReadOnlyList<string>? Faces, int? Quantity, decimal? UnitPrice, int? Stage);

public sealed record PlanItemsRequest(IReadOnlyList<PlanItemRequest>? Items);

public sealed record CreatePlanRequest(Guid? BasedOn);

public sealed record PlanItemResponse(
    Guid Id,
    Guid ProcedureId,
    string ProcedureCode,
    string ProcedureName,
    int? Tooth,
    IReadOnlyList<string> Faces,
    int Quantity,
    decimal UnitPrice,
    int Stage,
    int Position,
    string Status,
    decimal LineTotal);

/// <summary><c>Revision</c> is the <c>If-Match</c> value for replacing the items of a draft.</summary>
public sealed record PlanSummaryResponse(
    Guid Id,
    int Version,
    string Status,
    Guid AuthorUserId,
    string AuthorName,
    DateTimeOffset CreatedAt,
    Guid? BasedOnId,
    int Revision,
    int ItemCount,
    decimal Total);

public sealed record PlanResponse(PlanSummaryResponse Plan, IReadOnlyList<PlanItemResponse> Items);
