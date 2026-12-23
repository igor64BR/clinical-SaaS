namespace Clinical.Dentistry.Odontogram;

/// <summary>Pure validation of a batch (RF-ODO-01, D3). Keys are <c>items[i].field</c> so the screen can point at the item.</summary>
public static class EntryBatchValidator
{
    public const int MaxItems = 100;

    /// <summary>Catalog procedures of the active unit that the batch may use, by id.</summary>
    public static Dictionary<string, string[]> Validate(EntryBatchRequest request, IReadOnlySet<Guid> activeProcedureIds)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.EvolutionId is null || request.EvolutionId == Guid.Empty)
        {
            errors["evolutionId"] = ["Evolution is required."];
        }

        if (request.Items is not { Count: > 0 })
        {
            errors["items"] = ["At least one item is required."];
            return errors;
        }

        if (request.Items.Count > MaxItems)
        {
            errors["items"] = [$"At most {MaxItems} items per batch."];
            return errors;
        }

        for (var index = 0; index < request.Items.Count; index++)
        {
            ValidateItem(request.Items[index], $"items[{index}]", activeProcedureIds, errors);
        }

        return errors;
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

    private static void ValidateItem(EntryItemRequest item, string path, IReadOnlySet<Guid> activeProcedureIds, Dictionary<string, string[]> errors)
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

                if (item.ProcedureId is not null || item.Status is not null)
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
