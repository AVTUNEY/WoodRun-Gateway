namespace WoodRun.Plugins.Transform.StandardWebhooks;

internal static class StandardWebhooksHexNumber
{
    private const int BitsPerDigit = 4;
    private const int HexBase = 16;
    private const int DecimalBase = 10;
    private const int ExponentLimit = 100000;

    public static bool TryParse(ReadOnlySpan<char> text, out double value)
    {
        value = 0;
        var digits = 0;
        var fractionDigits = 0;
        var index = 0;
        var seenPoint = false;
        for (; index < text.Length; index++)
        {
            if (text[index] == '.' && !seenPoint)
            {
                seenPoint = true;
                continue;
            }

            if (!char.IsAsciiHexDigit(text[index]))
            {
                break;
            }

            value = value * HexBase + HexValue(text[index]);
            digits++;
            fractionDigits += seenPoint ? 1 : 0;
        }

        if (digits == 0 || !TryParseExponent(text[index..], out var exponent))
        {
            return false;
        }

        value = Math.ScaleB(value, exponent - fractionDigits * BitsPerDigit);
        return true;
    }

    private static bool TryParseExponent(ReadOnlySpan<char> text, out int exponent)
    {
        exponent = 0;
        if (text.IsEmpty)
        {
            return true;
        }

        if ((text[0] | 0x20) != 'p')
        {
            return false;
        }

        var negative = text.Length > 1 && text[1] == '-';
        var start = text.Length > 1 && text[1] is '+' or '-' ? 2 : 1;
        for (var index = start; index < text.Length; index++)
        {
            if (!char.IsAsciiDigit(text[index]))
            {
                return false;
            }

            exponent = Math.Min(exponent * DecimalBase + (text[index] - '0'), ExponentLimit);
        }

        exponent = negative ? -exponent : exponent;
        return text.Length > start;
    }

    private static int HexValue(char digit) => char.IsAsciiDigit(digit) ? digit - '0' : (digit | 0x20) - 'a' + DecimalBase;
}
