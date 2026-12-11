namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdShdictTests
{
    private const string NoSharedDicts = "WoodRun has no nginx shared dicts (D31, D44), so shdict_usage sends nothing; StatsdDefaultMetricsTests pins the count without shdict metrics";

    [Fact(DisplayName = "Plugin: statsd (log) metrics shdict_usage", Skip = NoSharedDicts)]
    public void Shdict_usage()
    {
    }

    [Theory(DisplayName = "Plugin: statsd (log) metrics shdict_usage in tag_style", Skip = NoSharedDicts)]
    [InlineData("dogstatsd")]
    [InlineData("influxdb")]
    [InlineData("librato")]
    [InlineData("signalfx")]
    public void Shdict_usage_in_tag_style(string style) => Assert.NotEmpty(style);

    [Fact(DisplayName = "Plugin: statsd (log) hostname_in_prefix shdict prefixes shdict metric names with the hostname", Skip = NoSharedDicts)]
    public void Hostname_in_prefix_shdict()
    {
    }
}
