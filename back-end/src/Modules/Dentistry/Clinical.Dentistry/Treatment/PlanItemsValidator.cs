using Clinical.Dentistry.Odontogram;

namespace Clinical.Dentistry.Treatment;

/// <summary>Pure validation of the items of a draft (RF-ODO-05). Keys are <c>items[i].field</c>.</summary>
public static class PlanItemsValidator
{
    public const int MaxItems = 100;

    public const int MaxQuantity = 99;

    public const int MaxStage = 20;

    public const decimal MaxUnitPrice = 9_999_999.99m;

    /// <param name="request">The new items.</param>
    /// <param name="activeProcedureIds">Active catalog procedures of the unit.</param>
    public static Dictionary<string, string[]> Validate(PlanItemsRequest request, IReadOnlySet<Guid> activeProcedureIds)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Items is null)
        {
            errors["items"] = ["Items are required (an empty list clears the draft)."];
            return errors;
        }

        if (request.Items.Count > MaxItems)
        {
            errors["items"] = [$"At most {MaxItems} items per plan."];
            return errors;
        }

        for (var index = 0; index < request.Items.Count; index++)
        {
            ValidateItem(request.Items[index], $"items[{index}]", activeProcedureIds, errors);
        }

        return errors;
    }

    private static void ValidateItem(PlanItemRequest item, string path, IReadOnlySet<Guid> activeProcedureIds, Dictionary<string, string[]> errors)
    {
        if (item.ProcedureId is not { } procedureId || !activeProcedureIds.Contains(procedureId))
        {
            errors[$"{path}.procedureId"] = ["Procedure is required and must be active in the catalog of the unit."];
        }

        if (item.Tooth is null && item.Faces is { Count: > 0 })
        {
            errors[$"{path}.faces"] = ["Faces need a tooth."];
        }
        else if (item.Tooth is not null)
        {
            foreach (var (key, messages) in EntryBatchValidator.ValidateTooth(item.Tooth, item.Faces, path))
            {
                errors[key] = messages;
            }
        }

        if (item.Quantity is not (>= 1 and <= MaxQuantity))
        {
            errors[$"{path}.quantity"] = [$"Quantity must be between 1 and {MaxQuantity}."];
        }

        if (item.UnitPrice is < 0 or > MaxUnitPrice)
        {
            errors[$"{path}.unitPrice"] = [$"Unit price must be between 0 and {MaxUnitPrice}."];
        }

        if (item.Stage is not (>= 1 and <= MaxStage))
        {
            errors[$"{path}.stage"] = [$"Stage must be between 1 and {MaxStage}."];
        }
    }
}
