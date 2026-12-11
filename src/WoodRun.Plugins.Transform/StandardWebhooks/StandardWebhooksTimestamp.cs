using System.Globalization;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Transform.StandardWebhooks;

internal static class StandardWebhooksTimestamp
{
    public const int MaximumTextLength = 32;

    private const double InvalidTimestamp = 0;
    private const string NumberFormat = "G14";
    private const string Infinity = "inf";
    private const string LongInfinity = "infinity";
    private const string NotANumber = "nan";
    private const string Whitespace = " \t\n\v\f\r";
    private const NumberStyles DecimalStyle = NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;

    public static double Parse(ReadOnlySpan<char> text) => TryParse(text.Trim(Whitespace), out var value) ? value : InvalidTimestamp;

    public static int Format(double value, Span<char> destination)
    {
        if (value == 0 || !double.IsFinite(value))
        {
            var special = LuaNumberText.Format(value);
            special.CopyTo(destination);
            return special.Length;
        }

        value.TryFormat(destination, out var written, NumberFormat, CultureInfo.InvariantCulture);
        destination[..written].Replace('E', 'e');
        return written;
    }

    private static bool TryParse(ReadOnlySpan<char> text, out double value)
    {
        var negative = text.Length > 0 && text[0] == '-';
        var unsigned = text.Length > 0 && text[0] is '-' or '+' ? text[1..] : text;
        var parsed = TryParseUnsigned(unsigned, out var magnitude);
        value = negative && !double.IsNaN(magnitude) ? -magnitude : magnitude;
        return parsed;
    }

    private static bool TryParseUnsigned(ReadOnlySpan<char> text, out double value)
    {
        if (text.Length > 0 && text[0] >= 'A')
        {
            return TryParseSpecial(text, out value);
        }

        if (text.Length > 1 && text[0] == '0' && (text[1] | 0x20) == 'x')
        {
            return StandardWebhooksHexNumber.TryParse(text[2..], out value);
        }

        value = InvalidTimestamp;
        return IsDecimal(text) && double.TryParse(text, DecimalStyle, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryParseSpecial(ReadOnlySpan<char> text, out double value)
    {
        var infinite = text.Equals(Infinity, StringComparison.OrdinalIgnoreCase) || text.Equals(LongInfinity, StringComparison.OrdinalIgnoreCase);
        var notANumber = text.Equals(NotANumber, StringComparison.OrdinalIgnoreCase);
        value = infinite ? double.PositiveInfinity : notANumber ? double.NaN : InvalidTimestamp;
        return infinite || notANumber;
    }

    private static bool IsDecimal(ReadOnlySpan<char> text)
    {
        var index = SkipDigits(text, 0);
        var digits = index;
        if (index < text.Length && text[index] == '.')
        {
            var fraction = index + 1;
            index = SkipDigits(text, fraction);
            digits += index - fraction;
        }

        if (digits == 0)
        {
            return false;
        }

        return index == text.Length || ((text[index] | 0x20) == 'e' && IsExponent(text[(index + 1)..]));
    }

    private static bool IsExponent(ReadOnlySpan<char> text)
    {
        var start = text.Length > 0 && text[0] is '+' or '-' ? 1 : 0;
        var end = SkipDigits(text, start);
        return end > start && end == text.Length;
    }

    private static int SkipDigits(ReadOnlySpan<char> text, int index)
    {
        while (index < text.Length && char.IsAsciiDigit(text[index]))
        {
            index++;
        }

        return index;
    }
}
