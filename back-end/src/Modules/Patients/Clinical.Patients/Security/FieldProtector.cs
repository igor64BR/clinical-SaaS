using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Clinical.Patients.Security;

public sealed class FieldProtector : IFieldProtector
{
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _encryptionKey;
    private readonly byte[] _blindIndexKey;

    public FieldProtector(IOptions<PatientSecurityOptions> options)
    {
        _encryptionKey = ReadKey(options.Value.EncryptionKey, nameof(PatientSecurityOptions.EncryptionKey));
        _blindIndexKey = ReadKey(options.Value.BlindIndexKey, nameof(PatientSecurityOptions.BlindIndexKey));
    }

    public byte[] Protect(Guid tenantId, string plainText)
    {
        var plain = Encoding.UTF8.GetBytes(plainText);
        var result = new byte[NonceSize + TagSize + plain.Length];
        var nonce = result.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_encryptionKey, TagSize);
        aes.Encrypt(nonce, plain, result.AsSpan(NonceSize + TagSize), result.AsSpan(NonceSize, TagSize), tenantId.ToByteArray());
        return result;
    }

    public string Unprotect(Guid tenantId, byte[] protectedValue)
    {
        if (protectedValue.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("Protected value is too short.");
        }

        var plain = new byte[protectedValue.Length - NonceSize - TagSize];
        using var aes = new AesGcm(_encryptionKey, TagSize);
        aes.Decrypt(
            protectedValue.AsSpan(0, NonceSize),
            protectedValue.AsSpan(NonceSize + TagSize),
            protectedValue.AsSpan(NonceSize, TagSize),
            plain,
            tenantId.ToByteArray());
        return Encoding.UTF8.GetString(plain);
    }

    public byte[] BlindIndex(Guid tenantId, string field, string normalizedValue) =>
        HMACSHA256.HashData(_blindIndexKey, Encoding.UTF8.GetBytes($"{tenantId:N}|{field}|{normalizedValue}"));

    private static byte[] ReadKey(string? value, string name)
    {
        try
        {
            var key = Convert.FromBase64String(value ?? string.Empty);
            if (key.Length == KeySize)
            {
                return key;
            }
        }
        catch (FormatException)
        {
            // Falls through to the single error below, which never echoes the configured value.
        }

        throw new InvalidOperationException($"Patients:{name} must be a base64 encoded {KeySize}-byte key.");
    }
}
