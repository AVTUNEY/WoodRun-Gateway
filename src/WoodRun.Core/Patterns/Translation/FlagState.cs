namespace WoodRun.Core.Patterns.Translation;

internal readonly record struct FlagState(
    bool IgnoreCase,
    bool Multiline,
    bool DotAll,
    bool Extended,
    bool SwapGreed,
    bool AsciiOnly,
    bool NoAutoCapture,
    bool Crlf)
{
    public static FlagState ForRust() => default;

    public static FlagState ForPcre(string callSiteFlags) => default(FlagState) with
    {
        IgnoreCase = callSiteFlags.Contains('i', StringComparison.Ordinal),
        Multiline = callSiteFlags.Contains('m', StringComparison.Ordinal),
        DotAll = callSiteFlags.Contains('s', StringComparison.Ordinal),
        Extended = callSiteFlags.Contains('x', StringComparison.Ordinal),
        AsciiOnly = true,
    };
}
