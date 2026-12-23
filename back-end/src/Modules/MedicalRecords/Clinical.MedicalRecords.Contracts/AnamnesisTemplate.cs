using System.Text.Json;

namespace Clinical.MedicalRecords.Contracts;

public enum AnamnesisFieldType
{
    Text,
    Boolean,
    Choice,
    MultiChoice,
}

/// <summary>
/// One question of an anamnesis form. <c>Key</c> (and the option keys) double as i18n keys on the front end:
/// the back end never carries user facing text.
/// </summary>
/// <param name="Key">Stable machine key, lower kebab case.</param>
/// <param name="Type">Shape of the answer.</param>
/// <param name="Required">The answer must be present.</param>
/// <param name="IsAlert">A filled answer becomes a clinical alert at the top of the record (RF-PRO-03).</param>
/// <param name="Options">Allowed option keys of a choice field.</param>
public sealed record AnamnesisField(
    string Key,
    AnamnesisFieldType Type,
    bool Required = false,
    bool IsAlert = false,
    IReadOnlyList<string>? Options = null);

/// <summary>Anamnesis form defined by a specialty. The core validates answers against it and derives alerts from it.</summary>
public interface IAnamnesisTemplate
{
    /// <summary>Specialty code, for example <c>dentistry</c>.</summary>
    string Specialty { get; }

    /// <summary>Version of the form, stored with every answer set.</summary>
    string Version { get; }

    /// <summary>True while the clinical content still waits for the official definition (P-05).</summary>
    bool IsProvisional { get; }

    IReadOnlyList<AnamnesisField> Fields { get; }
}

/// <summary>Specialty payload attached to an evolution (RF-PRO-04). The core stores it as JSON after this check.</summary>
public interface IEvolutionExtension
{
    string Specialty { get; }

    /// <summary>Field to messages. An empty result means valid.</summary>
    IReadOnlyDictionary<string, string[]> Validate(JsonElement payload);
}
