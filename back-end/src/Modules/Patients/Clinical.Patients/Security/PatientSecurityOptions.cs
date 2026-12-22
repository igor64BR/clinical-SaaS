namespace Clinical.Patients.Security;

/// <summary>
/// Keys of the patient field protection (RNF-SEG-02, RNF-SEG-10). Two separate 32-byte keys, base64.
/// Configuration section <c>Patients</c>; Key Vault in Azure, user-secrets or compose in development.
/// </summary>
public sealed class PatientSecurityOptions
{
    public const string Section = "Patients";

    /// <summary>AES-256-GCM key for CPF and mobile.</summary>
    public string EncryptionKey { get; set; } = string.Empty;

    /// <summary>HMAC-SHA256 key for the blind indexes. Never reuse the encryption key.</summary>
    public string BlindIndexKey { get; set; } = string.Empty;
}
