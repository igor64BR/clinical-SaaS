using Clinical.SharedKernel.Persistence;

namespace Clinical.Patients;

/// <summary>Patient of one organization (D-05). CPF and mobile are encrypted; the name is clear for similarity search.</summary>
public sealed class Patient : ITenantOwned
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string? SocialName { get; set; }

    /// <summary>Lower case, accent free full and social names. Feeds the trigram index.</summary>
    public string SearchName { get; set; } = string.Empty;

    public byte[] CpfCipher { get; set; } = [];

    public byte[] CpfIndex { get; set; } = [];

    public DateOnly BirthDate { get; set; }

    public string? Email { get; set; }

    public byte[] MobileCipher { get; set; } = [];

    public byte[] MobileIndex { get; set; } = [];

    public string? Cep { get; set; }

    public string? Street { get; set; }

    public string? Number { get; set; }

    public string? Complement { get; set; }

    public string? District { get; set; }

    public string? City { get; set; }

    public string? State { get; set; }

    /// <summary>Linked account, if any. Always null until the account invite change.</summary>
    public Guid? UserId { get; set; }

    public Guid OriginUnitId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }
}
