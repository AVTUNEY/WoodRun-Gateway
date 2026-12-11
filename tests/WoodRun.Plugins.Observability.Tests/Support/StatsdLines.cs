using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal static class StatsdLines
{
    private const string Digits = @"\{d\+}";
    private const string OptionalDigits = @"\{d\*}";

    public static void Contains(IReadOnlyList<string> metrics, string expected)
    {
        var pattern = Pattern(expected);
        Assert.True(metrics.Any(metric => Regex.IsMatch(metric, pattern)), $"expected a metric like '{expected}' in:\n{string.Join('\n', metrics)}");
    }

    public static void DoesNotContain(IReadOnlyList<string> metrics, string unexpected)
    {
        var pattern = Pattern(unexpected);
        Assert.False(metrics.Any(metric => Regex.IsMatch(metric, pattern)), $"unexpected metric like '{unexpected}' in:\n{string.Join('\n', metrics)}");
    }

    public static void Matches(string expected, string metric) =>
        Assert.True(Regex.IsMatch(metric, Pattern(expected)), $"expected '{expected}', got '{metric}'");

    private static string Pattern(string expected) =>
        "^" + Regex.Escape(expected).Replace(Digits, @"\d+", StringComparison.Ordinal).Replace(OptionalDigits, @"\d*", StringComparison.Ordinal) + @"\z";
}
