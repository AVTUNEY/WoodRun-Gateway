namespace WoodRun.Router.Atc.Parsing.Literals;

internal static class RustIntegers
{
    public const string TooLarge = "number too large to fit in target type";
    public const string InvalidDigit = "invalid digit found in string";
    public const string Empty = "cannot parse integer from empty string";

    public static LiteralResult<long> Parse(string digits, int radix, long maximum = long.MaxValue)
    {
        if (digits.Length == 0)
        {
            return LiteralResult<long>.Fail(Empty);
        }

        var value = 0L;
        foreach (var character in digits)
        {
            var digit = DigitValue(character);
            if (digit < 0 || digit >= radix)
            {
                return LiteralResult<long>.Fail(InvalidDigit);
            }

            if (value > (maximum - digit) / radix)
            {
                return LiteralResult<long>.Fail(TooLarge);
            }

            value = (value * radix) + digit;
        }

        return LiteralResult<long>.Ok(value);
    }

    private static int DigitValue(char character) => character switch
    {
        >= '0' and <= '9' => character - '0',
        >= 'a' and <= 'z' => character - 'a' + 10,
        >= 'A' and <= 'Z' => character - 'A' + 10,
        _ => -1,
    };
}
