using WoodRun.Core.Patterns;
namespace WoodRun.Core.Patterns.Translation;

internal sealed class PatternTranslator(RegexDialect dialect)
{
    private const string PcreValidationPrefix = "rejected by the PCRE schema check: ";

    public PreparedPattern Translate(string pattern, string callSiteFlags)
    {
        var view = dialect == RegexDialect.Pcre ? SubjectView.Latin1Bytes : SubjectView.Utf16;
        try
        {
            if (dialect == RegexDialect.RustRoutePath)
            {
                ValidateAsPcre(pattern);
            }
            var source = view == SubjectView.Latin1Bytes ? Latin1View.FromText(pattern) : pattern;
            var flags = dialect == RegexDialect.Pcre ? FlagState.ForPcre(callSiteFlags) : FlagState.ForRust();
            var discovery = TranslationPass.Run(new TranslationState(source, dialect, flags, null, 0));
            var final = TranslationPass.Run(new TranslationState(source, dialect, flags, discovery.Names, discovery.CaptureCount));
            return new PreparedPattern(Prefix(flags) + final.Output, null, final.Names, view);
        }
        catch (UnsupportedRegexConstructException exception)
        {
            return new PreparedPattern(pattern, exception.Message, new Dictionary<string, int>(), view);
        }
    }

    private static void ValidateAsPcre(string pattern)
    {
        var result = new PatternTranslator(RegexDialect.Pcre).Translate(pattern, string.Empty);
        if (result.Error is not null)
        {
            throw new UnsupportedRegexConstructException(PcreValidationPrefix + result.Error);
        }
    }

    private static string Prefix(FlagState flags)
    {
        var enabled = (flags.Multiline ? "m" : string.Empty) + (flags.DotAll ? "s" : string.Empty);
        return enabled.Length == 0 ? string.Empty : "(?" + enabled + ")";
    }
}
