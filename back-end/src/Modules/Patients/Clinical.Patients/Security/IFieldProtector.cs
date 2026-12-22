namespace Clinical.Patients.Security;

/// <summary>Field level encryption and blind indexes for patient identifiers.</summary>
public interface IFieldProtector
{
    /// <summary>AES-GCM, random nonce, tenant bound as associated data. Output: nonce, tag, cipher text.</summary>
    byte[] Protect(Guid tenantId, string plainText);

    /// <exception cref="System.Security.Cryptography.CryptographicException">Wrong tenant, wrong key or tampered data.</exception>
    string Unprotect(Guid tenantId, byte[] protectedValue);

    /// <summary>HMAC-SHA256 over tenant id, field label and normalized value, with one key for every tenant.</summary>
    byte[] BlindIndex(Guid tenantId, string field, string normalizedValue);
}
