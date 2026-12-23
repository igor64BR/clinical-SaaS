namespace Clinical.Dentistry.Odontogram;

/// <summary>Pure validation of a batch (RF-ODO-01, D3). Keys are <c>items[i].field</c> so the screen can point at the item.</summary>
public static class EntryBatchValidator
{
    public const int MaxItems = 100;

    private static readonly Dictionary<Guid, PendingPlanItem> EmptyPlan = [];

    /// <summary>Pending item of the active plan that a done procedure may complete.</summary>
    public sealed record PendingPlanItem(Guid ProcedureId, int? Tooth);

    /// <param name="request">The batch.</param>
    /// <param name="activeProcedureIds">Catalog procedures of the active unit that the batch may use.</param>
    /// <param name="pendingPlanItems">Pending items of the active plan of the patient, by id. Null means none.</param>
    public static Dictionary<string, string[]> Validate(
        EntryBatchRequest request,
        IReadOnlySet<Guid> activeProcedureIds,
        IReadOnlyDictionary<Guid, PendingPlanItem>? pendingPlanItems = null)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.EvolutionId is null || request.EvolutionId == Guid.Empty)
        {
            errors["evolutionId"] = ["Evolution is required."];
        }

        ValidateItems(request.Items, activeProcedureIds, pendingPlanItems, errors);
        return errors;
    }

    /// <summary>The item rules of a batch without the evolution: used by the server-side draft (1 to <see cref="MaxItems"/> items).</summary>
    public static Dictionary<string, string[]> ValidateItems(
        IReadOnlyList<EntryItemRequest>? items,
        IReadOnlySet<Guid> activeProcedureIds,
        IReadOnlyDictionary<Guid, PendingPlanItem>? pendingPlanItems = null)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateItems(items, activeProcedureIds, pendingPlanItems, errors);
        return errors;
    }

    private static void ValidateItems(
        IReadOnlyList<EntryItemRequest>? items,
        IReadOnlySet<Guid> activeProcedureIds,
        IReadOnlyDictionary<Guid, PendingPlanItem>? pendingPlanItems,
        Dictionary<string, string[]> errors)
    {
        if (items is not { Count: > 0 })
        {
            errors["items"] = ["At least one item is required."];
            return;
        }

        if (items.Count > MaxItems)
        {
            errors["items"] = [$"At most {MaxItems} items per batch."];
            return;
        }

        for (var index = 0; index < items.Count; index++)
        {
            ValidateItem(items[index], $"items[{index}]", activeProcedureIds, pendingPlanItems ?? EmptyPlan, errors);
        }

        foreach (var duplicate in items.Select((item, index) => (item.PlanItemId, index)).Where(x => x.PlanItemId is not null).GroupBy(x => x.PlanItemId).Where(g => g.Count() > 1).SelectMany(g => g.Skip(1)))
        {
            errors[$"items[{duplicate.index}].planItemId"] = ["A plan item can be completed once per batch."];
        }
    }

    public static Dictionary<string, string[]> ValidateTooth(int? tooth, IReadOnlyList<string>? faces, string field)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateToothAndFaces(tooth, faces, field, errors);
        return errors;
    }

    /// <summary>Distinct faces in canonical order.</summary>
    public static string[] Normalize(IReadOnlyList<string>? faces) =>
        [.. DentistryLegend.Faces.Where(face => faces?.Any(given => string.Equals(given, face, StringComparison.OrdinalIgnoreCase)) == true)];

    private static void ValidateItem(
        EntryItemRequest item,
        string path,
        IReadOnlySet<Guid> activeProcedureIds,
        IReadOnlyDictionary<Guid, PendingPlanItem> pendingPlanItems,
        Dictionary<string, string[]> errors)
    {
        ValidateToothAndFaces(item.Tooth, item.Faces, path, errors);
        switch (item.Kind)
        {
            case EntryKinds.Condition:
                if (!DentistryLegend.IsCondition(item.Code))
                {
                    errors[$"{path}.code"] = ["Unknown condition code."];
                }
                else if (DentistryLegend.IsWholeToothOnly(item.Code!) && item.Faces is { Count: > 0 })
                {
                    errors[$"{path}.faces"] = ["This condition applies to the whole tooth."];
                }

                if (item.ProcedureId is not null || item.Status is not null || item.PlanItemId is not null)
                {
                    errors[$"{path}.kind"] = ["A condition has neither procedure nor status."];
                }

                break;
            case EntryKinds.Procedure:
                if (item.ProcedureId is not { } procedureId || !activeProcedureIds.Contains(procedureId))
                {
                    errors[$"{path}.procedureId"] = ["Procedure is required and must be active in the catalog of the unit."];
                }

                if (item.Status != EntryStatuses.Done)
                {
                    errors[$"{path}.status"] = ["Only done procedures are recorded here; planned ones come from the treatment plan."];
                }

                if (item.PlanItemId is { } planItemId)
                {
                    if (!pendingPlanItems.TryGetValue(planItemId, out var planned))
                    {
                        errors[$"{path}.planItemId"] = ["Not a pending item of the active plan of this patient."];
                    }
                    else if (planned.ProcedureId != item.ProcedureId || (planned.Tooth is { } plannedTooth && plannedTooth != item.Tooth))
                    {
                        errors[$"{path}.planItemId"] = ["The procedure and tooth must match the plan item."];
                    }
                }

                break;
            default:
                errors[$"{path}.kind"] = ["Kind must be condition or procedure."];
                break;
        }
    }

    private static void ValidateToothAndFaces(int? tooth, IReadOnlyList<string>? faces, string path, Dictionary<string, string[]> errors)
    {
        if (tooth is not { } number || !Fdi.IsValid(number))
        {
            errors[$"{path}.tooth"] = ["Tooth must be a valid FDI number (11-48 or 51-85)."];
        }

        if (faces is not null && faces.Any(face => !DentistryLegend.Faces.Contains(face, StringComparer.OrdinalIgnoreCase)))
        {
            errors[$"{path}.faces"] = ["Faces must be among M, D, O, V, L."];
        }
    }
}
