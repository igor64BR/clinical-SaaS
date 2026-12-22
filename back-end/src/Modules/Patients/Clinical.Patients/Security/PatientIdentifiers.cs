using System.Globalization;
using System.Text;

namespace Clinical.Patients.Security;

/// <summary>Normalization of the identifiers that are encrypted or searched. Same rules on write and on search.</summary>
public static class PatientIdentifiers
{
    private const string Brazil = "+55";

    /// <summary>11 digits with valid check digits, or null.</summary>
    public static string? NormalizeCpf(string? input)
    {
        if (string.IsNullOrWhiteSpace(input) || input.Any(c => !char.IsAsciiDigit(c) && c is not ('.' or '-' or ' ')))
        {
            return null;
        }

        var digits = new string(input.Where(char.IsAsciiDigit).ToArray());
        return digits.Length == 11 && digits.Distinct().Count() > 1 && HasValidCheckDigits(digits) ? digits : null;
    }

    /// <summary>E.164 (<c>+</c> and 8 to 15 digits), assuming Brazil for 10 or 11 local digits; or null.</summary>
    public static string? NormalizeMobile(string? input)
    {
        if (string.IsNullOrWhiteSpace(input) || input.Any(c => !char.IsAsciiDigit(c) && c is not ('+' or '(' or ')' or '-' or ' ')))
        {
            return null;
        }

        var digits = new string(input.Where(char.IsAsciiDigit).ToArray());
        if (input.TrimStart().StartsWith('+'))
        {
            return digits.Length is >= 8 and <= 15 && digits[0] != '0' ? "+" + digits : null;
        }

        return digits.Length is 10 or 11 && digits[0] != '0' ? Brazil + digits : null;
    }

    /// <summary>Lower case, no accents, single spaces. Stored in <c>search_name</c> and used on the query term.</summary>
    public static string NormalizeName(string? input)
    {
        var decomposed = (input ?? string.Empty).Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        {
            builder.Append(char.ToLowerInvariant(c));
        }

        return string.Join(' ', builder.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static bool HasValidCheckDigits(string digits)
    {
        var values = digits.Select(c => c - '0').ToArray();
        return CheckDigit(values, 9) == values[9] && CheckDigit(values, 10) == values[10];
    }

    private static int CheckDigit(int[] values, int length)
    {
        var sum = 0;
        for (var i = 0; i < length; i++)
        {
            sum += values[i] * (length + 1 - i);
        }

        var rest = sum * 10 % 11;
        return rest == 10 ? 0 : rest;
    }
}
