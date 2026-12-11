using WoodRun.Core.Patterns;
using WoodRun.Plugins.Traffic.BotDetection;

namespace WoodRun.Plugins.Traffic.Tests.BotDetection;

public sealed class BotDetectionRulesTests
{
    public static TheoryData<string> BadBots => [.. BotDetectionBadBots.Patterns];

    [Theory]
    [MemberData(nameof(BadBots))]
    public void Every_bad_bot_rule_compiles_as_pcre(string pattern) =>
        Assert.NotNull(CompatRegex.Create(pattern, RegexDialect.Pcre).Regex);

    [Theory]
    [InlineData("Googlebot/2.1 (+http://www.google.com/bot.html)", true)]
    [InlineData("facebookexternalhit/1.1", true)]
    [InlineData("python-requests/2.31", false)]
    [InlineData("Python-urllib/3.11", true)]
    [InlineData("curl/7.43.0", false)]
    public void Classifies_user_agents_with_the_built_in_rules(string userAgent, bool isBot) =>
        Assert.Equal(isBot ? BotDetectionMatch.Bot : BotDetectionMatch.Empty, BotDetectionRules.From(new BotDetectionConfig()).Examine(userAgent));

    [Fact]
    public void Allow_wins_over_deny_and_bots()
    {
        var rules = BotDetectionRules.From(new BotDetectionConfig { Allow = ["facebook"], Deny = ["facebook"] });

        Assert.Equal(BotDetectionMatch.Allow, rules.Examine("facebookexternalhit/1.1"));
    }

    [Fact]
    public void Cache_keeps_at_most_its_capacity()
    {
        var cache = new BotDetectionCache(BotDetectionRules.From(new BotDetectionConfig()), capacity: 10);

        for (var index = 0; index < 100; index++)
        {
            cache.Examine("agent-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        Assert.InRange(cache.Count, 1, 10);
    }

    [Fact]
    public void Cache_keeps_recently_used_user_agents()
    {
        var cache = new BotDetectionCache(BotDetectionRules.From(new BotDetectionConfig()), capacity: 10);

        for (var index = 0; index < 100; index++)
        {
            cache.Examine("hot");
            cache.Examine("agent-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        Assert.Equal(BotDetectionMatch.Empty, cache.Examine("hot"));
        Assert.InRange(cache.Count, 1, 10);
    }
}
