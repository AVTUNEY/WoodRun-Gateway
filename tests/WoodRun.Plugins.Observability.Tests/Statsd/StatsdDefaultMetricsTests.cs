using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdDefaultMetricsTests
{
    private const int DefaultMetricsCount = 12;
    private const string Workspace = StatsdDeclarative.WorkspaceId;

    [Fact(DisplayName = "Plugin: statsd (log) metrics logs over UDP with default metrics")]
    public async Task Logs_default_metrics()
    {
        var metrics = (await new StatsdScenario("{}", Exact: true).RunAsync(DefaultMetricsCount)).Metrics;

        Assert.Equal(DefaultMetricsCount, metrics.Count);
        AssertDefaultMetrics(metrics, "woodrun", "statsd1", StatsdDeclarative.RouteId(1));
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics logs over UDP with default metrics and new prefix")]
    public async Task Logs_default_metrics_with_new_prefix()
    {
        var metrics = (await new StatsdScenario("""{"prefix":"prefix"}""", 13, Exact: true).RunAsync(DefaultMetricsCount)).Metrics;

        Assert.Equal(DefaultMetricsCount, metrics.Count);
        AssertDefaultMetrics(metrics, "prefix", "statsd13", StatsdDeclarative.RouteId(13));
    }

    [Fact(DisplayName = "Plugin: statsd (log) won't send the same metric multiple times")]
    public async Task Sends_each_metric_once()
    {
        var metrics = (await new StatsdScenario("{}", ServiceName: "statsd", Exact: true).RunAsync(DefaultMetricsCount)).Metrics;

        Assert.Equal(DefaultMetricsCount, metrics.Count);
        Assert.Equal(DefaultMetricsCount, metrics.Distinct(StringComparer.Ordinal).Count());
    }

    private static void AssertDefaultMetrics(IReadOnlyList<string> metrics, string prefix, string service, string routeId)
    {
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.request.count:1|c");
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.request.size:{{d+}}|c");
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.response.size:{{d+}}|c");
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.latency:{{d+}}|ms");
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.status.200:1|c");
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.upstream_latency:{{d*}}|ms");
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.gateway_latency:{{d*}}|ms");
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.user.uniques:robert|s");
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.user.robert.request.count:1|c");
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.user.robert.status.200:1|c");
        StatsdLines.Contains(metrics, $"{prefix}.service.{service}.workspace.{Workspace}.status.200:1|c");
        StatsdLines.Contains(metrics, $"{prefix}.route.{routeId}.user.robert.status.200:1|c");
    }
}
