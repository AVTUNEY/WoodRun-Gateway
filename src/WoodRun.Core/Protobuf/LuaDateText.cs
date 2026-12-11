using System.Globalization;
using System.Text.RegularExpressions;

namespace WoodRun.Core.Protobuf;

internal static partial class LuaDateText
{
    private const string IsoFormat = "yyyy-MM-dd'T'HH:mm:ss";
    private const int MicrosecondDigits = 6;
    private const double MaximumSeconds = 253402300799;
    private const double MinimumSeconds = -62135596800;

    public static bool TryParse(string text, out double seconds, out long microseconds)
    {
        seconds = 0;
        microseconds = 0;
        var match = IsoDate().Match(text);
        if (!match.Success || !TryDateTime(match, out var date))
        {
            return false;
        }

        var offsetMinutes = OffsetMinutes(match);
        microseconds = Microseconds(match.Groups["fraction"].Value);
        var whole = (date - DateTime.UnixEpoch).Ticks / TimeSpan.TicksPerSecond - (offsetMinutes * 60L);
        seconds = whole + (microseconds / 1_000_000.0);
        return true;
    }

    public static string? Format(double seconds)
    {
        if (double.IsNaN(seconds) || seconds < MinimumSeconds || seconds > MaximumSeconds)
        {
            return null;
        }

        return DateTime.UnixEpoch.AddSeconds(Math.Floor(seconds)).ToString(IsoFormat, CultureInfo.InvariantCulture);
    }

    private static bool TryDateTime(Match match, out DateTime date)
    {
        date = default;
        var parts = new int[6];
        string[] names = ["year", "month", "day", "hour", "minute", "second"];
        for (var index = 0; index < names.Length; index++)
        {
            var group = match.Groups[names[index]];
            parts[index] = group.Success ? int.Parse(group.Value, CultureInfo.InvariantCulture) : 0;
        }

        if (parts[0] < 1 || parts[1] is < 1 or > 12 || parts[2] < 1 || parts[2] > DateTime.DaysInMonth(parts[0], parts[1]) || parts[3] > 23 || parts[4] > 59 || parts[5] > 59)
        {
            return false;
        }

        date = new DateTime(parts[0], parts[1], parts[2], parts[3], parts[4], parts[5], DateTimeKind.Utc);
        return true;
    }

    private static long OffsetMinutes(Match match)
    {
        if (!match.Groups["sign"].Success)
        {
            return 0;
        }

        var hours = int.Parse(match.Groups["offsetHours"].Value, CultureInfo.InvariantCulture);
        var minutes = match.Groups["offsetMinutes"].Success ? int.Parse(match.Groups["offsetMinutes"].Value, CultureInfo.InvariantCulture) : 0;
        var total = (hours * 60) + minutes;
        return match.Groups["sign"].Value == "-" ? -total : total;
    }

    private static long Microseconds(string fraction)
    {
        if (fraction.Length == 0)
        {
            return 0;
        }

        var digits = fraction.Length > MicrosecondDigits ? fraction[..MicrosecondDigits] : fraction.PadRight(MicrosecondDigits, '0');
        return long.Parse(digits, CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"^\s*(?<year>\d{4})-(?<month>\d{1,2})-(?<day>\d{1,2})(?:[Tt ](?<hour>\d{1,2}):(?<minute>\d{2})(?::(?<second>\d{2})(?:[.,](?<fraction>\d+))?)?)?\s*(?:[Zz]|(?<sign>[+-])(?<offsetHours>\d{1,2})(?::?(?<offsetMinutes>\d{2}))?)?\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex IsoDate();
}
