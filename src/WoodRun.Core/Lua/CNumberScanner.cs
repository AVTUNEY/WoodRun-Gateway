using System.Globalization;
using System.Text;

namespace WoodRun.Core.Lua;

internal static class CNumberScanner
{
    public static int Scan(ReadOnlySpan<byte> text, out double value, bool allowSpecial = true)
    {
        value = 0;
        var signLength = text.Length > 0 && text[0] is (byte)'-' or (byte)'+' ? 1 : 0;
        var negative = signLength == 1 && text[0] == (byte)'-';
        var body = text[signLength..];
        var length = allowSpecial ? ScanSpecial(body, out value) : 0;
        if (length == 0)
        {
            length = IsHexPrefix(body) ? ScanHex(body, out value) : ScanDecimal(body, out value);
        }

        if (length == 0)
        {
            return 0;
        }

        value = negative ? -value : value;
        return signLength + length;
    }

    private static int ScanSpecial(ReadOnlySpan<byte> body, out double value)
    {
        value = 0;
        if (StartsWithIgnoreCase(body, "infinity"u8) || StartsWithIgnoreCase(body, "inf"u8))
        {
            value = double.PositiveInfinity;
            return StartsWithIgnoreCase(body, "infinity"u8) ? 8 : 3;
        }

        if (!StartsWithIgnoreCase(body, "nan"u8))
        {
            return 0;
        }

        value = double.NaN;
        if (body.Length > 3 && body[3] == (byte)'(' && body[4..].IndexOf((byte)')') is var close and >= 0)
        {
            return 5 + close;
        }

        return 3;
    }

    private static bool StartsWithIgnoreCase(ReadOnlySpan<byte> text, ReadOnlySpan<byte> prefix) =>
        text.Length >= prefix.Length && Ascii.EqualsIgnoreCase(text[..prefix.Length], prefix);

    private static bool IsHexPrefix(ReadOnlySpan<byte> body) =>
        body.Length > 2 && body[0] == (byte)'0' && (body[1] | 0x20) == (byte)'x'
        && (IsHex(body[2]) || (body[2] == (byte)'.' && body.Length > 3 && IsHex(body[3])));

    private static int ScanHex(ReadOnlySpan<byte> body, out double value)
    {
        var index = 2;
        value = 0;
        while (index < body.Length && IsHex(body[index]))
        {
            value = (value * 16) + HexValue(body[index++]);
        }

        if (index < body.Length && body[index] == (byte)'.')
        {
            index++;
            var scale = 1.0 / 16;
            while (index < body.Length && IsHex(body[index]))
            {
                value += HexValue(body[index++]) * scale;
                scale /= 16;
            }
        }

        var exponentLength = ExponentLength(body[index..], (byte)'p');
        if (exponentLength > 0)
        {
            value *= Math.Pow(2, int.Parse(body.Slice(index + 1, exponentLength - 1), CultureInfo.InvariantCulture));
        }

        return index + exponentLength;
    }

    private static int ScanDecimal(ReadOnlySpan<byte> body, out double value)
    {
        value = 0;
        var index = CountDigits(body, 0);
        var digits = index;
        if (index < body.Length && body[index] == (byte)'.')
        {
            var fraction = CountDigits(body, index + 1);
            digits += fraction;
            index += 1 + fraction;
        }

        if (digits == 0)
        {
            return 0;
        }

        index += ExponentLength(body[index..], (byte)'e');
        value = double.Parse(body[..index], NumberStyles.Float, CultureInfo.InvariantCulture);
        return index;
    }

    private static int ExponentLength(ReadOnlySpan<byte> text, byte marker)
    {
        if (text.Length < 2 || (text[0] | 0x20) != marker)
        {
            return 0;
        }

        var signLength = text[1] is (byte)'+' or (byte)'-' ? 1 : 0;
        var digits = CountDigits(text, 1 + signLength);
        return digits == 0 ? 0 : 1 + signLength + digits;
    }

    private static int CountDigits(ReadOnlySpan<byte> text, int start)
    {
        var index = start;
        while (index < text.Length && char.IsAsciiDigit((char)text[index]))
        {
            index++;
        }

        return index - start;
    }

    private static bool IsHex(byte character) => char.IsAsciiHexDigit((char)character);

    private static int HexValue(byte character) => character <= (byte)'9' ? character - '0' : (character | 0x20) - 'a' + 10;
}
