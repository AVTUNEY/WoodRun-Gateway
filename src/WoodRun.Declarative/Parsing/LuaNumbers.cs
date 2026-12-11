using System.Globalization;

namespace WoodRun.Declarative.Parsing;

internal static class LuaNumbers
{
    private const string HexPrefix = "0x";

    public static double? Parse(string text)
    {
        var trimmed = text.Trim();
        var negative = trimmed.StartsWith('-');
        var unsigned = trimmed.TrimStart('-', '+');
        if (unsigned.Length == 0 || trimmed.Length - unsigned.Length > 1)
        {
            return null;
        }

        var value = unsigned.StartsWith(HexPrefix, StringComparison.OrdinalIgnoreCase)
            ? Hexadecimal(unsigned[HexPrefix.Length..])
            : Decimal(unsigned);
        return value is { } number && negative ? -number : value;
    }

    private static double? Decimal(string text)
    {
        if (!char.IsAsciiDigit(text[0]) && text[0] != '.')
        {
            return null;
        }

        return double.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    private static double? Hexadecimal(string text) =>
        text.Length > 0 && long.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
}
