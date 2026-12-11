using System.Globalization;

namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal static class ResponseRatelimitingIncrements
{
    private const NumberStyles DecimalStyles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;

    public static double?[]? Parse(string? header, ResponseRatelimitingName[] names)
    {
        if (header is null)
        {
            return null;
        }

        var increments = new double?[names.Length];
        var remaining = header.AsSpan();
        while (true)
        {
            var comma = remaining.IndexOf(',');
            Apply(comma < 0 ? remaining : remaining[..comma], names, increments);
            if (comma < 0)
            {
                return increments;
            }

            remaining = remaining[(comma + 1)..];
        }
    }

    private static void Apply(ReadOnlySpan<char> part, ResponseRatelimitingName[] names, double?[] increments)
    {
        var equals = part.IndexOf('=');
        if (equals < 0 || part[(equals + 1)..].Contains('='))
        {
            return;
        }

        var name = Strip(part[..equals]);
        for (var index = 0; index < names.Length; index++)
        {
            if (name.SequenceEqual(names[index].Name))
            {
                increments[index] = ToNumber(Strip(part[(equals + 1)..]));
                return;
            }
        }
    }

    private static double? ToNumber(ReadOnlySpan<char> text)
    {
        var negative = text.Length > 0 && text[0] == '-';
        var unsigned = text.Length > 0 && text[0] is '-' or '+' ? text[1..] : text;
        if (unsigned.Length > 2 && unsigned[0] == '0' && unsigned[1] is 'x' or 'X')
        {
            return long.TryParse(unsigned[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var hex) ? (negative ? -hex : hex) : null;
        }

        return double.TryParse(text, DecimalStyles, CultureInfo.InvariantCulture, out var number) ? number : null;
    }

    private static ReadOnlySpan<char> Strip(ReadOnlySpan<char> value) => value.Trim(" \t\n\v\f\r");
}
