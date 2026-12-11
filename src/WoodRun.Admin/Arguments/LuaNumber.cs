using System.Globalization;
using System.Text.RegularExpressions;

namespace WoodRun.Admin.Arguments;

internal static partial class LuaNumber
{
    private static readonly char[] _whitespace = [' ', '\t', '\n', '\v', '\f', '\r'];

    public static double? Parse(string text)
    {
        var trimmed = text.Trim(_whitespace);
        if (DecimalNumber().IsMatch(trimmed))
        {
            return double.Parse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        var hex = HexNumber().Match(trimmed);
        if (!hex.Success)
        {
            return null;
        }

        var magnitude = (double)ulong.Parse(hex.Groups["digits"].Value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        return hex.Groups["sign"].Value == "-" ? -magnitude : magnitude;
    }

    [GeneratedRegex(@"^[+-]?([0-9]+\.?[0-9]*|\.[0-9]+)([eE][+-]?[0-9]+)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex DecimalNumber();

    [GeneratedRegex(@"^(?<sign>[+-]?)0[xX](?<digits>[0-9a-fA-F]{1,16})\z", RegexOptions.CultureInvariant)]
    private static partial Regex HexNumber();
}
