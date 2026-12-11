using System.Globalization;
using System.Text.RegularExpressions;

namespace WoodRun.Configuration.Parsing;

internal static partial class LuaNumber
{
    private const string SignificantDigitsFormat = "G14";
    private const string HexPrefix = "0x";
    private const string PositiveInfinityText = "inf";
    private const string NegativeInfinityText = "-inf";
    private const string NotANumberText = "nan";

    public static bool TryParse(string text, out double value)
    {
        value = 0;
        var trimmed = LuaWhitespace.Strip(text);
        if (DecimalNumber().IsMatch(trimmed))
        {
            return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        var match = HexNumber().Match(trimmed);
        if (!match.Success)
        {
            return false;
        }

        return TryParseHex(match, out value);
    }

    public static double? Parse(string text) => TryParse(text, out var value) ? value : null;

    public static string Format(double value)
    {
        if (double.IsNaN(value))
        {
            return NotANumberText;
        }

        if (double.IsInfinity(value))
        {
            return value > 0 ? PositiveInfinityText : NegativeInfinityText;
        }

        return value.ToString(SignificantDigitsFormat, CultureInfo.InvariantCulture).Replace('E', 'e');
    }

    public static bool IsInteger(double value) => Math.Floor(value) == value;

    private static bool TryParseHex(Match match, out double value)
    {
        var digits = match.Groups["digits"].Value;
        var parsed = ulong.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var magnitude);
        value = match.Groups["sign"].Value == "-" ? -(double)magnitude : magnitude;
        return parsed;
    }

    [GeneratedRegex(@"^[+-]?([0-9]+\.?[0-9]*|\.[0-9]+)([eE][+-]?[0-9]+)?$")]
    private static partial Regex DecimalNumber();

    [GeneratedRegex(@"^(?<sign>[+-]?)" + HexPrefix + @"(?<digits>[0-9a-fA-F]{1,16})$", RegexOptions.IgnoreCase)]
    private static partial Regex HexNumber();
}
