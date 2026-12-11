using System.Globalization;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaLuaNumber
{
    private const string HexPrefix = "0x";

    public static double? Parse(string text)
    {
        var trimmed = text.Trim();
        var negative = trimmed.StartsWith('-');
        var unsigned = negative || trimmed.StartsWith('+') ? trimmed[1..] : trimmed;
        if (unsigned.StartsWith(HexPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return long.TryParse(unsigned[HexPrefix.Length..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var hex) ? (negative ? -hex : hex) : null;
        }

        if (unsigned.Length == 0 || !IsDecimalText(unsigned))
        {
            return null;
        }

        return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private static bool IsDecimalText(string text)
    {
        foreach (var character in text)
        {
            if (!char.IsAsciiDigit(character) && character is not ('.' or 'e' or 'E' or '+' or '-'))
            {
                return false;
            }
        }

        return true;
    }
}
