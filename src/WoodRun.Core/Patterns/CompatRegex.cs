using System.Text.RegularExpressions;
using WoodRun.Core.Patterns.Translation;

namespace WoodRun.Core.Patterns;

public sealed class CompatRegex
{
    private static readonly TimeSpan _backtrackingTimeout = TimeSpan.FromMilliseconds(100);

    private readonly Regex _primary;
    private readonly Regex? _capturingTwin;
    private readonly bool _latin1;

    private CompatRegex(Regex primary, Regex? capturingTwin, IReadOnlyDictionary<string, int> names, bool latin1)
    {
        _primary = primary;
        _capturingTwin = capturingTwin;
        _latin1 = latin1;
        CaptureNames = names;
        CaptureCount = primary.GetGroupNumbers().Max();
    }

    public IReadOnlyDictionary<string, int> CaptureNames { get; }

    public int CaptureCount { get; }

    public static CompatRegexResult Create(string pattern, RegexDialect dialect, string callSiteFlags = "")
    {
        ArgumentNullException.ThrowIfNull(pattern);
        var prepared = new PatternTranslator(dialect).Translate(pattern, callSiteFlags ?? "");
        if (prepared.Error is not null)
        {
            return CompatRegexResult.Fail(prepared.Error);
        }

        var latin1 = prepared.View == SubjectView.Latin1Bytes;
        if (RegexFactory.TryNonBacktracking(prepared.Pattern) is { } linear)
        {
            var twin = linear.GetGroupNumbers().Length > 1 ? RegexFactory.Backtracking(prepared.Pattern, _backtrackingTimeout) : null;
            return CompatRegexResult.Ok(new CompatRegex(linear, twin, prepared.CaptureNames, latin1));
        }

        return RegexFactory.TryBacktracking(prepared.Pattern, _backtrackingTimeout) switch
        {
            { Regex: { } backtracking } => CompatRegexResult.Ok(new CompatRegex(backtracking, null, prepared.CaptureNames, latin1)),
            var failed => CompatRegexResult.Fail(failed.Error!),
        };
    }

    public bool IsMatch(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        try
        {
            return _primary.IsMatch(_latin1 ? Latin1View.FromText(input) : input);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    public CompatMatch? Match(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var subject = _latin1 ? Latin1View.FromText(input) : input;
        try
        {
            var regex = _capturingTwin is not null && subject.Contains('\n', StringComparison.Ordinal) ? _capturingTwin : _primary;
            var match = regex.Match(subject);
            return match.Success ? new CompatMatch(match.Index, Groups(match), CaptureNames) : null;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    private string?[] Groups(Match match)
    {
        var groups = new string?[CaptureCount + 1];
        for (var number = 0; number <= CaptureCount; number++)
        {
            var group = match.Groups[number];
            groups[number] = group.Success ? (_latin1 ? Latin1View.ToText(group.Value) : group.Value) : null;
        }

        return groups;
    }
}
