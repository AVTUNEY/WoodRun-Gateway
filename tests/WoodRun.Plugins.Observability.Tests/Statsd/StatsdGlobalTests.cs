using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdGlobalTests
{
    private const int UnmatchedMetricsCount = 7;

    [Fact(DisplayName = "Plugin: statsd (log) configures globally sends default metrics with global.matched namespace")]
    public async Task Sends_unmatched_metrics() => AssertUnmatched(await RunAsync("{}"));

    [Fact(DisplayName = "Plugin: statsd (log) in batches configures globally sends default metrics with global.matched namespace")]
    public async Task Sends_unmatched_metrics_in_batches() => AssertUnmatched(await RunAsync("""{"queue_size":2}"""));

    private static async Task<IReadOnlyList<string>> RunAsync(string config)
    {
        await using var server = new StatsdMetricServer();
        var plugins = string.Join(',', StatsdDeclarative.KeyAuth, StatsdDeclarative.Plugin("statsd", config, server.Port));
        await using var gateway = await StatsdGateway.StartAsync(StatsdDeclarative.Config(StatsdScenario.Username, StatsdScenario.CustomId, [], plugins: plugins));

        var (status, _) = await StatsdRequests.GetAsync(gateway.Proxy, "logging1.test", "/request?apikey=" + StatsdDeclarative.ApiKey);

        Assert.Equal(HttpStatusCode.NotFound, status);
        return await server.CollectExactlyAsync(UnmatchedMetricsCount);
    }

    private static void AssertUnmatched(IReadOnlyList<string> metrics)
    {
        Assert.Equal(UnmatchedMetricsCount, metrics.Count);
        StatsdLines.Contains(metrics, "woodrun.global.unmatched.request.count:1|c");
        StatsdLines.Contains(metrics, "woodrun.global.unmatched.latency:{d+}|ms");
        StatsdLines.Contains(metrics, "woodrun.global.unmatched.request.size:{d+}|c");
        StatsdLines.Contains(metrics, "woodrun.global.unmatched.status.404:1|c");
        StatsdLines.Contains(metrics, "woodrun.global.unmatched.response.size:{d+}|c");
        StatsdLines.DoesNotContain(metrics, "woodrun.global.unmatched.upstream_latency:{d*}|ms");
        StatsdLines.Contains(metrics, "woodrun.global.unmatched.gateway_latency:{d+}|ms");
        StatsdLines.DoesNotContain(metrics, "woodrun.global.unmatched.user.uniques:robert|s");
        StatsdLines.DoesNotContain(metrics, "woodrun.global.unmatched.user.robert.request.count:1|c");
        StatsdLines.DoesNotContain(metrics, "woodrun.global.unmatched.user.robert.status.404:1|c");
        StatsdLines.DoesNotContain(metrics, $"woodrun.global.unmatched.workspace.{StatsdDeclarative.WorkspaceId}.status.200:1|c");
        StatsdLines.Contains(metrics, $"woodrun.global.unmatched.workspace.{StatsdDeclarative.WorkspaceId}.status.404:1|c");
        Assert.DoesNotContain(metrics, static metric => metric.StartsWith("woodrun.route.", StringComparison.Ordinal));
    }
}
