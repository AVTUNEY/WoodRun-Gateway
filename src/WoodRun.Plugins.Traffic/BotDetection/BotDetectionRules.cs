using WoodRun.Core.Patterns;

namespace WoodRun.Plugins.Traffic.BotDetection;

internal sealed class BotDetectionRules(CompatRegex[] allow, CompatRegex[] deny)
{
    private static readonly CompatRegex[] _bots = Compile(BotDetectionBadBots.Patterns);

    public static BotDetectionRules From(BotDetectionConfig config) =>
        new(Compile(config.Allow ?? []), Compile(config.Deny ?? []));

    public BotDetectionMatch Examine(string userAgent)
    {
        var stripped = Strip(userAgent);
        if (AnyMatches(allow, stripped))
        {
            return BotDetectionMatch.Allow;
        }

        if (AnyMatches(deny, stripped))
        {
            return BotDetectionMatch.Deny;
        }

        return AnyMatches(_bots, stripped) ? BotDetectionMatch.Bot : BotDetectionMatch.Empty;
    }

    private static bool AnyMatches(CompatRegex[] rules, string userAgent)
    {
        foreach (var rule in rules)
        {
            if (rule.IsMatch(userAgent))
            {
                return true;
            }
        }

        return false;
    }

    private static string Strip(string value)
    {
        var span = value.AsSpan();
        var start = 0;
        while (start < span.Length && IsSpace(span[start]))
        {
            start++;
        }

        var end = span.Length;
        while (end > start && IsSpace(span[end - 1]))
        {
            end--;
        }

        return start == 0 && end == span.Length ? value : value[start..end];
    }

    private static bool IsSpace(char character) => character is ' ' or (>= '\t' and <= '\r');

    private static CompatRegex[] Compile(IReadOnlyList<string> patterns) =>
        [.. patterns.Select(static pattern => CompatRegex.Create(pattern, RegexDialect.Pcre).Regex).OfType<CompatRegex>()];
}
