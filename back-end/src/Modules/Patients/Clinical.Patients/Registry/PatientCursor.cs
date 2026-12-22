using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace Clinical.Patients.Registry;

/// <summary>Opaque keyset cursor: mode, sort key and id of the last item, base64url encoded.</summary>
public sealed record PatientCursor(char Mode, string Key, Guid Id)
{
    public const char RecentMode = 'r';
    public const char SearchMode = 's';

    public static PatientCursor Recent(DateTimeOffset activityAt, Guid id) =>
        new(RecentMode, activityAt.UtcTicks.ToString(CultureInfo.InvariantCulture), id);

    public static PatientCursor Search(string searchName, Guid id) => new(SearchMode, searchName, id);

    public DateTimeOffset ActivityAt => new(long.Parse(Key, CultureInfo.InvariantCulture), TimeSpan.Zero);

    public string Encode() => Base64Url.EncodeToString(Encoding.UTF8.GetBytes($"{Mode}|{Id:N}|{Key}"));

    public static bool TryDecode(string value, char expectedMode, out PatientCursor? cursor)
    {
        cursor = null;
        string text;
        try
        {
            text = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(value));
        }
        catch (FormatException)
        {
            return false;
        }

        var parts = text.Split('|', 3);
        if (parts.Length != 3 || parts[0].Length != 1 || parts[0][0] != expectedMode || !Guid.TryParseExact(parts[1], "N", out var id))
        {
            return false;
        }

        if (expectedMode == RecentMode && !IsValidTicks(parts[2]))
        {
            return false;
        }

        cursor = new PatientCursor(expectedMode, parts[2], id);
        return true;
    }

    private static bool IsValidTicks(string value) =>
        long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
        && ticks >= DateTimeOffset.MinValue.UtcTicks
        && ticks <= DateTimeOffset.MaxValue.UtcTicks;
}
