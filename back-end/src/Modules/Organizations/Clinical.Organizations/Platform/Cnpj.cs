namespace Clinical.Organizations.Platform;

/// <summary>CNPJ rules: 14 digits with both check digits; punctuation is accepted and stripped.</summary>
public static class Cnpj
{
    private static readonly int[] FirstWeights = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] SecondWeights = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    /// <summary>Digits only, or null when the value is not a valid CNPJ.</summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits = new string(value.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length != 14 || digits.Distinct().Count() == 1)
        {
            return null;
        }

        var first = CheckDigit(digits, FirstWeights);
        var second = CheckDigit(digits, SecondWeights);
        return digits[12] - '0' == first && digits[13] - '0' == second ? digits : null;
    }

    private static int CheckDigit(string digits, int[] weights)
    {
        var sum = 0;
        for (var i = 0; i < weights.Length; i++)
        {
            sum += (digits[i] - '0') * weights[i];
        }

        var rest = sum % 11;
        return rest < 2 ? 0 : 11 - rest;
    }
}
