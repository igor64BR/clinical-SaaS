using Clinical.Patients.Security;
using Microsoft.Extensions.Options;

namespace Clinical.IntegrationTests.Patients;

public sealed class FieldSecurityTests
{
    private static readonly Guid TenantA = Guid.Parse("a0000000-0000-0000-0000-00000000000a");
    private static readonly Guid TenantB = Guid.Parse("b0000000-0000-0000-0000-00000000000b");

    private static FieldProtector Protector() =>
        new(Options.Create(new PatientSecurityOptions
        {
            EncryptionKey = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray()),
            BlindIndexKey = Convert.ToBase64String(Enumerable.Range(101, 32).Select(i => (byte)i).ToArray()),
        }));

    [Theory]
    [InlineData("529.982.247-25", "52998224725")]
    [InlineData(" 52998224725 ", "52998224725")]
    [InlineData("529.982.247-24", null)]
    [InlineData("11111111111", null)]
    [InlineData("1234", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Cpf_is_normalized_to_eleven_valid_digits(string? input, string? expected) =>
        Assert.Equal(expected, PatientIdentifiers.NormalizeCpf(input));

    [Theory]
    [InlineData("+55 (11) 98765-4321", "+5511987654321")]
    [InlineData("11987654321", "+5511987654321")]
    [InlineData("+5511987654321", "+5511987654321")]
    [InlineData("abc", null)]
    [InlineData("123", null)]
    public void Mobile_is_normalized_to_e164(string input, string? expected) =>
        Assert.Equal(expected, PatientIdentifiers.NormalizeMobile(input));

    [Fact]
    public void Search_name_drops_accents_case_and_extra_spaces() =>
        Assert.Equal("joao conceicao", PatientIdentifiers.NormalizeName("  João   CONCEIÇÃO "));

    [Fact]
    public void Blind_index_is_deterministic_per_tenant()
    {
        var protector = Protector();

        Assert.Equal(protector.BlindIndex(TenantA, "cpf", "52998224725"), protector.BlindIndex(TenantA, "cpf", "52998224725"));
    }

    [Fact]
    public void Blind_index_differs_between_tenants_and_fields()
    {
        var protector = Protector();

        Assert.NotEqual(protector.BlindIndex(TenantA, "cpf", "52998224725"), protector.BlindIndex(TenantB, "cpf", "52998224725"));
        Assert.NotEqual(protector.BlindIndex(TenantA, "cpf", "52998224725"), protector.BlindIndex(TenantA, "mobile", "52998224725"));
    }

    [Fact]
    public void Encryption_round_trips_and_is_not_deterministic()
    {
        var protector = Protector();

        var first = protector.Protect(TenantA, "52998224725");
        var second = protector.Protect(TenantA, "52998224725");

        Assert.NotEqual(first, second);
        Assert.Equal("52998224725", protector.Unprotect(TenantA, first));
        Assert.DoesNotContain("52998224725", System.Text.Encoding.UTF8.GetString(first));
    }

    [Fact]
    public void Ciphertext_is_bound_to_its_tenant_and_rejects_tampering()
    {
        var protector = Protector();
        var cipher = protector.Protect(TenantA, "52998224725");

        Assert.ThrowsAny<System.Security.Cryptography.CryptographicException>(() => protector.Unprotect(TenantB, cipher));
        cipher[^1] ^= 0x01;
        Assert.ThrowsAny<System.Security.Cryptography.CryptographicException>(() => protector.Unprotect(TenantA, cipher));
    }

    [Fact]
    public void Missing_or_short_keys_fail_fast()
    {
        var options = Options.Create(new PatientSecurityOptions { EncryptionKey = "", BlindIndexKey = "" });

        Assert.Throws<InvalidOperationException>(() => new FieldProtector(options));
    }
}
