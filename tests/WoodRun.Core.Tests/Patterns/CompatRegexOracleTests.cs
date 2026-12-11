using WoodRun.Core.Patterns;

namespace WoodRun.Core.Tests.Patterns;

public sealed class CompatRegexOracleTests
{
    private const string HeaderCasePrefix = "header.";

    public static TheoryData<string> Cases() => [.. RegexOracleCase.Ids];

    [Theory]
    [MemberData(nameof(Cases))]
    public void Agrees_with_the_reference_engine(string id)
    {
        var oracle = RegexOracleCase.Get(id);

        var compiled = CompatRegex.Create(oracle.Pattern, oracle.Dialect, oracle.Flags);

        Assert.True(oracle.Accepted == (compiled.Regex is not null), $"accepted: expected {oracle.Accepted}, error: {compiled.Error}");
        if (compiled.Regex is { } regex)
        {
            _ = regex.Match("warmup");
            _ = regex.Match("warmup\n");
        }

        foreach (var expected in oracle.Results)
        {
            var subject = id.StartsWith(HeaderCasePrefix, StringComparison.Ordinal) ? expected.Subject.ToLowerInvariant() : expected.Subject;
            var match = compiled.Regex!.Match(subject);
            var anchoredMiss = oracle.Flags.Contains('a', StringComparison.Ordinal) && match is not null && match.Index != 0;
            Assert.True(expected.Matched == (match is not null && !anchoredMiss), $"subject {expected.Subject}");
            if (expected.Matched)
            {
                Assert.Equal(expected.Groups, Trim(match!.Groups));
            }
        }
    }

    private static List<string?> Trim(IReadOnlyList<string?> groups)
    {
        var trimmed = groups.ToList();
        while (trimmed.Count > 0 && trimmed[^1] is null)
        {
            trimmed.RemoveAt(trimmed.Count - 1);
        }

        return trimmed;
    }
}
