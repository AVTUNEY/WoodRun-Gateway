using System.Globalization;

namespace WoodRun.Core.Patterns.Translation;

internal static class QuantifierTranslator
{
    private const int MaxRepetition = 65535;

    public static bool TryTranslate(TranslationState state)
    {
        var quantifier = state.Reader.Peek() == '{' ? ReadCounted(state) : state.Reader.Next().ToString();
        if (quantifier is null)
        {
            return false;
        }
        PrepareTarget(state);
        var lazySuffix = state.Reader.TryConsume("?");
        var lazy = lazySuffix != state.Flags.SwapGreed;
        var possessive = state.IsPcre && !lazySuffix && state.Reader.TryConsume("+");
        var atomStart = state.LastAtomStart;
        state.Output.Append(quantifier + (lazy ? "?" : string.Empty));
        if (possessive)
        {
            state.Output.Wrap(atomStart, "(?>", ")");
        }
        state.MarkQuantified();
        return true;
    }

    private static void PrepareTarget(TranslationState state)
    {
        switch (state.LastAtomKind)
        {
            case AtomKind.None:
                throw TranslationState.Unsupported("quantifier does not follow a repeatable item");
            case AtomKind.Assertion when state.IsPcre:
                throw TranslationState.Unsupported("quantifier does not follow a repeatable item");
            case AtomKind.Quantified when state.IsPcre:
                throw TranslationState.Unsupported("quantifier does not follow a repeatable item");
            case AtomKind.Quantified:
                state.Output.Wrap(state.LastAtomStart, "(?:", ")");
                break;
            default:
                break;
        }
    }

    private static string? ReadCounted(TranslationState state)
    {
        var reader = state.Reader;
        var start = reader.Position;
        reader.Next();
        var min = ReadNumber(reader);
        var hasComma = reader.TryConsume(",");
        var max = hasComma ? ReadNumber(reader) : min;
        if (!reader.TryConsume("}") || (min is null && (max is null || !state.IsPcre)))
        {
            reader.Position = start;
            return state.IsPcre ? null : throw TranslationState.Unsupported("invalid repetition quantifier");
        }
        return Format(min ?? 0, max, hasComma);
    }

    private static int? ReadNumber(PatternReader reader)
    {
        reader.ReadWhile(static c => c == ' ');
        var digits = reader.ReadWhile(char.IsAsciiDigit);
        reader.ReadWhile(static c => c == ' ');
        return digits.Length == 0 ? null : int.Parse(digits, CultureInfo.InvariantCulture);
    }

    private static string Format(int min, int? max, bool hasComma)
    {
        if (min > MaxRepetition || max > MaxRepetition)
        {
            throw TranslationState.Unsupported("number too big in {} quantifier");
        }
        if (max < min)
        {
            throw TranslationState.Unsupported("numbers out of order in {} quantifier");
        }
        var minText = min.ToString(CultureInfo.InvariantCulture);
        if (!hasComma)
        {
            return "{" + minText + "}";
        }
        return max is null ? "{" + minText + ",}" : "{" + minText + "," + max.Value.ToString(CultureInfo.InvariantCulture) + "}";
    }
}
