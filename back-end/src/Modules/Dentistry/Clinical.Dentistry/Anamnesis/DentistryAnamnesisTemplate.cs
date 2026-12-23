using Clinical.MedicalRecords.Contracts;

namespace Clinical.Dentistry.Anamnesis;

/// <summary>
/// Default dentistry anamnesis. PROVISIONAL: the final clinical content is open decision P-05 and
/// must be replaced (bump <see cref="Version"/>) once it is made.
/// </summary>
internal sealed class DentistryAnamnesisTemplate : IAnamnesisTemplate
{
    public string Specialty => "dentistry";

    public string Version => "provisional-1";

    public bool IsProvisional => true;

    public IReadOnlyList<AnamnesisField> Fields { get; } =
    [
        new("chief-complaint", AnamnesisFieldType.Text, Required: true),
        new("allergies", AnamnesisFieldType.Text, IsAlert: true),
        new("medications", AnamnesisFieldType.Text, IsAlert: true),
        new(
            "systemic-conditions",
            AnamnesisFieldType.MultiChoice,
            IsAlert: true,
            Options: ["diabetes", "hypertension", "heart-disease", "bleeding-disorder", "pregnancy", "hepatitis", "hiv", "other"]),
        new("uses-anticoagulant", AnamnesisFieldType.Boolean, IsAlert: true),
        new("anesthesia-complication", AnamnesisFieldType.Boolean, IsAlert: true),
        new("smoker", AnamnesisFieldType.Boolean),
        new("last-dental-visit", AnamnesisFieldType.Text),
    ];
}
