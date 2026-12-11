using System.Text;

namespace WoodRun.Core.Patterns.Translation;

internal static class InlineFlags
{
    private const string RustFlags = "imsUuxR";
    private const string PcreFlags = "imsxnU";
    private const string NetPassThroughRust = "ims";
    private const string NetPassThroughPcre = "ms";

    public static void Translate(TranslationState state, int start)
    {
        var text = state.Reader.ReadWhile(static c => c is not (':' or ')'));
        var scoped = state.Reader.Next() == ':';
        if (text.Length == 0 && scoped)
        {
            GroupTranslator.Push(state, start, "(?:", GroupKind.Plain);
            return;
        }
        if (text.Length == 0 || text == "-")
        {
            throw TranslationState.Unsupported("empty flag group");
        }
        var (flags, passThrough) = Apply(state, text);
        if (scoped)
        {
            GroupTranslator.Push(state, start, "(?" + passThrough + ":", GroupKind.Plain);
            state.Flags = flags;
            return;
        }
        state.Flags = flags;
        if (passThrough.Length > 0)
        {
            state.Output.Append("(?" + passThrough + ")");
        }
    }

    private static (FlagState Flags, string PassThrough) Apply(TranslationState state, string text)
    {
        var allowed = state.IsPcre ? PcreFlags : RustFlags;
        var netFlags = state.IsPcre ? NetPassThroughPcre : NetPassThroughRust;
        var flags = state.Flags;
        var enabled = new StringBuilder();
        var disabled = new StringBuilder();
        var on = true;
        foreach (var flag in text)
        {
            if (flag == '-' && on)
            {
                on = false;
                continue;
            }
            if (!allowed.Contains(flag, StringComparison.Ordinal))
            {
                throw TranslationState.Unsupported($"unrecognized inline flag '{flag}'");
            }
            flags = With(flags, flag, on, state.IsPcre);
            if (netFlags.Contains(flag, StringComparison.Ordinal))
            {
                (on ? enabled : disabled).Append(flag);
            }
        }
        RejectCrlfMultiline(flags);
        return (flags, enabled + (disabled.Length > 0 ? "-" + disabled : string.Empty));
    }

    private static FlagState With(FlagState flags, char flag, bool on, bool isPcre) => flag switch
    {
        'i' => flags with { IgnoreCase = on },
        'm' => flags with { Multiline = on },
        's' => flags with { DotAll = on },
        'x' => flags with { Extended = on },
        'U' => flags with { SwapGreed = on },
        'u' when !isPcre => flags with { AsciiOnly = !on },
        'n' => flags with { NoAutoCapture = on },
        'R' => flags with { Crlf = on },
        _ => throw TranslationState.Unsupported($"unrecognized inline flag '{flag}'"),
    };

    private static void RejectCrlfMultiline(FlagState flags)
    {
        if (flags.Crlf && flags.Multiline)
        {
            throw TranslationState.Unsupported("CRLF mode (R) combined with multi-line mode is not supported");
        }
    }
}
