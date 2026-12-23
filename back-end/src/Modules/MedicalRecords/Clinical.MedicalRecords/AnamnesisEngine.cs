using System.Text.Json;
using Clinical.MedicalRecords.Contracts;

namespace Clinical.MedicalRecords;

/// <summary>Validates answers against a template and derives clinical alerts from them. Pure: no I/O.</summary>
internal static class AnamnesisEngine
{
    public const int MaxAnswerLength = 1000;

    public const int MaxAlertNoteLength = 300;

    public static Dictionary<string, string[]> Validate(IAnamnesisTemplate template, JsonElement answers)
    {
        var errors = new Dictionary<string, string[]>();
        if (answers.ValueKind != JsonValueKind.Object)
        {
            errors["answers"] = ["Answers must be a JSON object."];
            return errors;
        }

        var fields = template.Fields.ToDictionary(field => field.Key, StringComparer.Ordinal);
        var present = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in answers.EnumerateObject())
        {
            if (!fields.TryGetValue(property.Name, out var field))
            {
                errors[$"answers.{property.Name}"] = ["Unknown field."];
                continue;
            }

            if (property.Value.ValueKind == JsonValueKind.Null)
            {
                continue;
            }

            if (CheckValue(field, property.Value) is { } message)
            {
                errors[$"answers.{field.Key}"] = [message];
            }
            else if (!IsBlank(field, property.Value))
            {
                present.Add(field.Key);
            }
        }

        foreach (var field in template.Fields.Where(field => field.Required && !present.Contains(field.Key)))
        {
            errors[$"answers.{field.Key}"] = ["Required."];
        }

        return errors;
    }

    /// <summary>Alerts from filled alert fields of the template. Keys the template no longer knows are ignored.</summary>
    public static IReadOnlyList<ClinicalAlert> Alerts(IAnamnesisTemplate? template, JsonElement answers, string? alertNote)
    {
        var alerts = new List<ClinicalAlert>();
        if (template is not null && answers.ValueKind == JsonValueKind.Object)
        {
            foreach (var field in template.Fields.Where(field => field.IsAlert))
            {
                if (answers.TryGetProperty(field.Key, out var value) && value.ValueKind != JsonValueKind.Null && CheckValue(field, value) is null && !IsBlank(field, value) && !IsNegative(value))
                {
                    alerts.Add(new ClinicalAlert("anamnesis", field.Key, Describe(value)));
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(alertNote))
        {
            alerts.Add(new ClinicalAlert("free-text", "note", alertNote));
        }

        return alerts;
    }

    private static string? CheckValue(AnamnesisField field, JsonElement value) =>
        field.Type switch
        {
            AnamnesisFieldType.Text when value.ValueKind != JsonValueKind.String => "Must be text.",
            AnamnesisFieldType.Text when value.GetString()!.Length > MaxAnswerLength => $"At most {MaxAnswerLength} characters.",
            AnamnesisFieldType.Boolean when value.ValueKind is not (JsonValueKind.True or JsonValueKind.False) => "Must be true or false.",
            AnamnesisFieldType.Choice when value.ValueKind != JsonValueKind.String || !(field.Options?.Contains(value.GetString()!) ?? false) => "Not an allowed option.",
            AnamnesisFieldType.MultiChoice => CheckMulti(field, value),
            _ => null,
        };

    private static string? CheckMulti(AnamnesisField field, JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Array)
        {
            return "Must be a list of options.";
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || !(field.Options?.Contains(item.GetString()!) ?? false) || !seen.Add(item.GetString()!))
            {
                return "Not an allowed option.";
            }
        }

        return null;
    }

    private static bool IsBlank(AnamnesisField field, JsonElement value) =>
        field.Type switch
        {
            AnamnesisFieldType.Text => string.IsNullOrWhiteSpace(value.GetString()),
            AnamnesisFieldType.MultiChoice => value.GetArrayLength() == 0,
            _ => false,
        };

    private static bool IsNegative(JsonElement value) => value.ValueKind == JsonValueKind.False;

    private static string? Describe(JsonElement value) =>
        value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Array => string.Join(',', value.EnumerateArray().Select(item => item.GetString())),
            _ => null,
        };
}
