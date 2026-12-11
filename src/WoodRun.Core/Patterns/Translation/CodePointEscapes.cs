using System.Globalization;

namespace WoodRun.Core.Patterns.Translation;

internal static class CodePointEscapes
{
    private const int PcreMaxByte = 0xFF;
    private const int UnicodeMax = 0x10FFFF;
    private const int ControlMask = 0x40;

    public static int? TryRead(TranslationState state, char letter)
    {
        var simple = Simple(state, letter);
        if (simple is not null)
        {
            return simple;
        }
        return letter switch
        {
            'x' => Checked(state, ReadHex(state, state.IsPcre ? 0 : 2, 2)),
            'u' when !state.IsPcre => Checked(state, ReadHex(state, 4, 4)),
            'U' when !state.IsPcre => Checked(state, ReadHex(state, 8, 8)),
            'o' when state.IsPcre => Checked(state, ReadBracedOctal(state)),
            'c' when state.IsPcre => char.ToUpperInvariant(state.Reader.Next()) ^ ControlMask,
            '0' when state.IsPcre => ReadOctalDigits(state, 0, 2),
            _ => null,
        };
    }

    public static int ReadOctalDigits(TranslationState state, int initial, int maxDigits)
    {
        var value = initial;
        for (var count = 0; count < maxDigits && state.Reader.Peek() is >= '0' and <= '7'; count++)
        {
            value = (value * 8) + (state.Reader.Next() - '0');
        }
        return Checked(state, value);
    }

    private static int? Simple(TranslationState state, char letter) => letter switch
    {
        'a' => 0x07,
        'f' => 0x0C,
        't' => 0x09,
        'n' => 0x0A,
        'r' => 0x0D,
        'v' when !state.IsPcre => 0x0B,
        'e' when state.IsPcre => 0x1B,
        _ => null,
    };

    private static int ReadHex(TranslationState state, int minDigits, int maxDigits)
    {
        if (state.Reader.TryConsume("{"))
        {
            return Parse(state.Reader.ReadUntil('}'), NumberStyles.HexNumber);
        }
        var digits = new System.Text.StringBuilder();
        while (digits.Length < maxDigits && char.IsAsciiHexDigit(state.Reader.Peek()))
        {
            digits.Append(state.Reader.Next());
        }
        if (digits.Length < minDigits)
        {
            throw TranslationState.Unsupported("incomplete hexadecimal escape");
        }
        return digits.Length == 0 ? 0 : Parse(digits.ToString(), NumberStyles.HexNumber);
    }

    private static int ReadBracedOctal(TranslationState state)
    {
        if (!state.Reader.TryConsume("{"))
        {
            throw TranslationState.Unsupported("\\o must be followed by {");
        }
        var text = state.Reader.ReadUntil('}');
        return text.Length > 0 && text.All(static c => c is >= '0' and <= '7')
            ? text.Aggregate(0, static (value, c) => (value * 8) + (c - '0'))
            : throw TranslationState.Unsupported("invalid octal escape");
    }

    private static int Parse(string text, NumberStyles style) =>
        int.TryParse(text.Trim(), style, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw TranslationState.Unsupported($"invalid numeric escape '{text}'");

    private static int Checked(TranslationState state, int value)
    {
        var limit = state.IsPcre ? PcreMaxByte : UnicodeMax;
        if (value > limit || (!state.IsPcre && value is >= 0xD800 and <= 0xDFFF))
        {
            throw TranslationState.Unsupported($"character code point 0x{value:X} is too large or invalid");
        }
        return value;
    }
}
