using System.Security.Cryptography;
using System.Text;

namespace Clinical.DevSeed;

/// <summary>Name-based UUID v5 (RFC 4122) so seeded ids are stable across runs and machines.</summary>
public static class DeterministicGuid
{
    private static readonly Guid Namespace = new("5e1f6d3a-0c54-4c0e-9d3b-7f2a8c1b4e90");

    public static Guid Create(string name)
    {
        var namespaceBytes = Namespace.ToByteArray(bigEndian: true);
        var nameBytes = Encoding.UTF8.GetBytes(name);
        var input = new byte[namespaceBytes.Length + nameBytes.Length];
        namespaceBytes.CopyTo(input, 0);
        nameBytes.CopyTo(input, namespaceBytes.Length);

#pragma warning disable CA5350 // RFC 4122 v5 mandates SHA-1; used for stable ids, not for security.
        var hash = SHA1.HashData(input);
#pragma warning restore CA5350
        var bytes = hash[..16];
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x50);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes, bigEndian: true);
    }
}
