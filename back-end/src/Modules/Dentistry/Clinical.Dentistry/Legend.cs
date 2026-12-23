namespace Clinical.Dentistry;

/// <summary>FDI two-digit notation (RF-ODO-01). Permanent: quadrants 1-4, positions 1-8. Deciduous: quadrants 5-8, positions 1-5.</summary>
public static class Fdi
{
    public static IReadOnlyList<int> Permanent { get; } = [.. Enumerable.Range(1, 4).SelectMany(q => Enumerable.Range(1, 8).Select(n => q * 10 + n))];

    public static IReadOnlyList<int> Deciduous { get; } = [.. Enumerable.Range(5, 4).SelectMany(q => Enumerable.Range(1, 5).Select(n => q * 10 + n))];

    public static bool IsPermanent(int tooth) => tooth / 10 is >= 1 and <= 4 && tooth % 10 is >= 1 and <= 8;

    public static bool IsDeciduous(int tooth) => tooth / 10 is >= 5 and <= 8 && tooth % 10 is >= 1 and <= 5;

    public static bool IsValid(int tooth) => IsPermanent(tooth) || IsDeciduous(tooth);
}

/// <summary>
/// Fixed legend of the odontogram. Codes are stable keys (the screen translates them). Provisional until a dentist validates
/// the list (P-05); a change ships as a new change, never as an edit of stored codes.
/// </summary>
public static class DentistryLegend
{
    public const bool IsProvisional = true;

    /// <summary>Faces in canonical order. <c>O</c> also stands for the incisal edge of anterior teeth, <c>L</c> for palatal: only the label changes.</summary>
    public static IReadOnlyList<string> Faces { get; } = ["M", "D", "O", "V", "L"];

    public static IReadOnlyList<string> Conditions { get; } =
    [
        "caries", "restoration", "missing", "crown", "root-canal", "implant", "fracture", "sealant", "prosthesis", "extraction-indicated",
    ];

    /// <summary>Conditions that describe the whole tooth: no face allowed.</summary>
    public static IReadOnlyList<string> WholeToothOnly { get; } = ["missing", "implant", "extraction-indicated"];

    public static bool IsCondition(string? code) => code is not null && Conditions.Contains(code, StringComparer.Ordinal);

    public static bool IsWholeToothOnly(string code) => WholeToothOnly.Contains(code, StringComparer.Ordinal);
}
