using Clinical.SharedKernel.Persistence;

namespace Clinical.Dentistry;

/// <summary>Procedure of the catalog of one unit. Deactivated, never deleted: treatment plans reference it (RF-ODO-11).</summary>
public sealed class Procedure : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid UnitId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public decimal DefaultPrice { get; set; }

    /// <summary>Optional schedulable service of the catalog module.</summary>
    public Guid? ServiceId { get; set; }

    public bool Active { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
}

/// <summary>
/// One line of the odontogram ledger. Never updated or deleted: the database role has no such privilege.
/// A correction is another entry with <see cref="VoidsEntryId"/> set.
/// </summary>
public sealed class OdontogramEntry : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid UnitId { get; set; }

    public Guid PatientId { get; set; }

    /// <summary>FDI tooth number.</summary>
    public short Tooth { get; set; }

    /// <summary>Subset of M, D, O, V, L. Empty means the whole tooth.</summary>
    public string[] Faces { get; set; } = [];

    /// <summary><see cref="EntryKinds.Condition"/> or <see cref="EntryKinds.Procedure"/>.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Legend code of a condition, or the catalog code of a procedure (copied when recorded).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Null for a condition; <c>planned</c> or <c>done</c> for a procedure.</summary>
    public string? Status { get; set; }

    public Guid? ProcedureId { get; set; }

    public Guid? PlanItemId { get; set; }

    public Guid EvolutionId { get; set; }

    public Guid AuthorId { get; set; }

    public DateTimeOffset RecordedAt { get; set; }

    public Guid? VoidsEntryId { get; set; }

    public string? VoidReason { get; set; }
}

public sealed class TreatmentPlan : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid UnitId { get; set; }

    public Guid PatientId { get; set; }

    public int Version { get; set; }

    /// <summary><see cref="PlanStatuses"/>.</summary>
    public string Status { get; set; } = PlanStatuses.Draft;

    public Guid AuthorId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? BasedOnId { get; set; }

    /// <summary>Counts replacements of the items of a draft; the <c>If-Match</c> value.</summary>
    public int Revision { get; set; }
}

public sealed class TreatmentPlanItem : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid PlanId { get; set; }

    public Guid ProcedureId { get; set; }

    public short? Tooth { get; set; }

    public string[] Faces { get; set; } = [];

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public short Stage { get; set; }

    public short Position { get; set; }

    /// <summary><see cref="PlanItemStatuses"/>.</summary>
    public string Status { get; set; } = PlanItemStatuses.Pending;

    /// <summary>Odontogram entry that completed the item. Plain column: the ledger already points back through <c>plan_item_id</c>.</summary>
    public Guid? DoneEntryId { get; set; }
}

public static class EntryKinds
{
    public const string Condition = "condition";

    public const string Procedure = "procedure";
}

public static class EntryStatuses
{
    public const string Planned = "planned";

    public const string Done = "done";
}

public static class PlanStatuses
{
    public const string Draft = "draft";

    public const string Active = "active";

    public const string Superseded = "superseded";
}

public static class PlanItemStatuses
{
    public const string Pending = "pending";

    public const string Done = "done";
}

/// <summary>
/// Pending marks of one author on one patient, kept on the server until recorded or discarded.
/// Mutable and deletable (it is not clinical history); expires 7 days after the last save.
/// </summary>
public sealed class OdontogramDraft : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid UnitId { get; set; }

    public Guid PatientId { get; set; }

    public Guid AuthorId { get; set; }

    /// <summary>JSON array of batch items (jsonb).</summary>
    public string Items { get; set; } = "[]";

    /// <summary>Counts saves; the <c>If-Match</c> value.</summary>
    public int Version { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}
