using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdTagStyleTests
{
    private const int TaggedMetricsCount = 6;

    [Theory(DisplayName = "Plugin: statsd (log) metrics logs over UDP with default metrics with tag_style")]
    [InlineData("dogstatsd", 25)]
    [InlineData("influxdb", 26)]
    [InlineData("librato", 27)]
    [InlineData("signalfx", 28)]
    public async Task Logs_default_metrics_with_tags(string style, int index)
    {
        var run = await new StatsdScenario($$"""{"tag_style":"{{style}}"}""", index, KeyAuth: false, Exact: true).RunAsync(TaggedMetricsCount);

        var tags = $"service=statsd{index},route={StatsdDeclarative.RouteId(index)},workspace={StatsdDeclarative.WorkspaceId},node={run.Hostname},status=200";
        AssertDefaultTaggedMetrics(run.Metrics, style, "woodrun", tags);
    }

    [Theory(DisplayName = "Plugin: statsd (log) metrics logs over UDP with default metrics and new prefix with tag_style")]
    [InlineData("dogstatsd", 31)]
    [InlineData("influxdb", 32)]
    [InlineData("librato", 33)]
    [InlineData("signalfx", 34)]
    public async Task Logs_default_metrics_with_new_prefix_and_tags(string style, int index)
    {
        var run = await new StatsdScenario($$"""{"prefix":"prefix","tag_style":"{{style}}"}""", index, Exact: true).RunAsync(TaggedMetricsCount);

        var tags = $"service=statsd{index},route={StatsdDeclarative.RouteId(index)},workspace={StatsdDeclarative.WorkspaceId},consumer=robert,node={run.Hostname},status=200";
        AssertDefaultTaggedMetrics(run.Metrics, style, "prefix", tags);
    }

    [Theory(DisplayName = "Plugin: statsd (log) metrics request_size customer identifier with tag_style")]
    [InlineData("dogstatsd", 35)]
    [InlineData("influxdb", 36)]
    [InlineData("librato", 37)]
    [InlineData("signalfx", 38)]
    public async Task Logs_request_size_with_identifiers(string style, int index)
    {
        const string Metric = """{"name":"request_size","stat_type":"counter","sample_rate":1,"service_identifier":"service_id","workspace_identifier":"workspace_name","consumer_identifier":"consumer_id"}""";
        var run = await new StatsdScenario($$"""{"metrics":[{{Metric}}],"tag_style":"{{style}}"}""", index, Exact: true).RunAsync(1);

        var tags = $"service={StatsdDeclarative.ServiceId(index)},route={StatsdDeclarative.RouteId(index)},workspace=default,consumer={StatsdDeclarative.ConsumerId},node={run.Hostname},status=200";
        StatsdLines.Matches(Tagged(style, "woodrun", "request.size", "{d+}", "c", tags), Assert.Single(run.Metrics));
    }

    [Theory(DisplayName = "Plugin: statsd (log) hostname_in_prefix not work in tag_style mode")]
    [InlineData("dogstatsd", 104)]
    [InlineData("influxdb", 105)]
    [InlineData("librato", 106)]
    [InlineData("signalfx", 107)]
    public async Task Ignores_hostname_in_prefix_in_tag_mode(string style, int index)
    {
        var run = await new StatsdScenario($$"""{"hostname_in_prefix":true,"tag_style":"{{style}}"}""", index, ServiceName: null, Exact: true).RunAsync(TaggedMetricsCount);

        var tags = $"service=127.0.0.1,route={StatsdDeclarative.RouteId(index)},workspace={StatsdDeclarative.WorkspaceId},consumer=robert,node={run.Hostname},status=200";
        AssertDefaultTaggedMetrics(run.Metrics, style, "woodrun", tags);
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics skips the consumer metrics in tag mode")]
    public async Task Skips_consumer_metrics_in_tag_mode()
    {
        const string Metrics = """[{"name":"unique_users","stat_type":"set"},{"name":"status_count","stat_type":"counter","sample_rate":1},{"name":"request_count","stat_type":"counter","sample_rate":1}]""";
        var run = await new StatsdScenario($$"""{"metrics":{{Metrics}},"tag_style":"dogstatsd"}""", 25, KeyAuth: false, Exact: true).RunAsync(1);

        var tags = $"service:statsd25,route:{StatsdDeclarative.RouteId(25)},workspace:{StatsdDeclarative.WorkspaceId},node:{run.Hostname},status:200";
        StatsdLines.Matches($"woodrun.request.count:1|c|#{tags}", Assert.Single(run.Metrics));
    }

    internal static string Tagged(string style, string prefix, string stat, string value, string kind, string tags) => style switch
    {
        "dogstatsd" => $"{prefix}.{stat}:{value}|{kind}|#{tags.Replace('=', ':')}",
        "influxdb" => $"{prefix}.{stat},{tags}:{value}|{kind}",
        "librato" => $"{prefix}.{stat}#{tags}:{value}|{kind}",
        _ => $"{prefix}.{stat}[{tags}]:{value}|{kind}",
    };

    private static void AssertDefaultTaggedMetrics(IReadOnlyList<string> metrics, string style, string prefix, string tags)
    {
        Assert.Equal(TaggedMetricsCount, metrics.Count);
        StatsdLines.Contains(metrics, Tagged(style, prefix, "request.count", "1", "c", tags));
        StatsdLines.Contains(metrics, Tagged(style, prefix, "request.size", "{d+}", "c", tags));
        StatsdLines.Contains(metrics, Tagged(style, prefix, "response.size", "{d+}", "c", tags));
        StatsdLines.Contains(metrics, Tagged(style, prefix, "latency", "{d*}", "ms", tags));
        StatsdLines.Contains(metrics, Tagged(style, prefix, "upstream_latency", "{d*}", "ms", tags));
        StatsdLines.Contains(metrics, Tagged(style, prefix, "gateway_latency", "{d*}", "ms", tags));
    }
}
