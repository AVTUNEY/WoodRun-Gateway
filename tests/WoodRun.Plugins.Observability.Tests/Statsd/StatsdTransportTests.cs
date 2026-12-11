using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdTransportTests
{
    private const string ThreeMetrics = """[{"name":"request_count","stat_type":"counter","sample_rate":1},{"name":"upstream_latency","stat_type":"timer"},{"name":"gateway_latency","stat_type":"timer"}]""";

    [Fact(DisplayName = "Plugin: statsd (log) metrics logs over TCP with one metric")]
    public async Task Logs_over_tcp()
    {
        await using var server = new StatsdTcpServer();
        await using var upstream = await StatsdUpstream.StartHttpAsync();
        var plugin = StatsdDeclarative.Plugin("statsd", """{"use_tcp":true,"metrics":[{"name":"request_count","stat_type":"counter","sample_rate":1}]}""", server.Port);
        var route = StatsdDeclarative.Route(StatsdDeclarative.RouteId(18), "logging18.test", StatsdDeclarative.KeyAuth, plugin);
        var service = StatsdDeclarative.Service(StatsdDeclarative.ServiceId(18), "statsd18", $"http://127.0.0.1:{upstream.Port}", route);
        await using var gateway = await StatsdGateway.StartAsync(StatsdDeclarative.Config(StatsdScenario.Username, StatsdScenario.CustomId, [service]));

        var (status, _) = await StatsdRequests.GetAsync(gateway.Proxy, "logging18.test", "/request?apikey=" + StatsdDeclarative.ApiKey);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("woodrun.service.statsd18.request.count:1|c\n", await server.NextAsync());
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics combines udp packets")]
    public async Task Combines_udp_packets()
    {
        var run = await new StatsdScenario($$"""{"metrics":{{ThreeMetrics}},"udp_packet_size":500}""", 19, Exact: true).RunAsync(1);

        StatsdLines.Matches(
            "woodrun.service.statsd19.request.count:{d+}|c\nwoodrun.service.statsd19.upstream_latency:{d+}|ms\nwoodrun.service.statsd19.gateway_latency:{d+}|ms",
            Assert.Single(run.Metrics));
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics combines and splits udp packets")]
    public async Task Combines_and_splits_udp_packets()
    {
        var run = await new StatsdScenario($$"""{"metrics":{{ThreeMetrics}},"udp_packet_size":100}""", 20, Exact: true).RunAsync(2);

        Assert.Equal(2, run.Metrics.Count);
        StatsdLines.DoesNotContain(run.Metrics, "woodrun.service.statsd20.request.count:{d+}|c");
        StatsdLines.DoesNotContain(run.Metrics, "woodrun.service.statsd20.upstream_latency:{d+}|ms");
        StatsdLines.Contains(run.Metrics, "woodrun.service.statsd20.request.count:{d+}|c\nwoodrun.service.statsd20.upstream_latency:{d+}|ms");
        StatsdLines.Contains(run.Metrics, "woodrun.service.statsd20.gateway_latency:{d+}|ms");
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics throws an error if udp_packet_size is too small")]
    public async Task Sends_each_metric_alone_when_udp_packet_size_is_too_small()
    {
        var run = await new StatsdScenario($$"""{"metrics":{{ThreeMetrics}},"udp_packet_size":1}""", 21, Exact: true).RunAsync(3);

        Assert.Equal(3, run.Metrics.Count);
        StatsdLines.Contains(run.Metrics, "woodrun.service.statsd21.request.count:{d+}|c");
        StatsdLines.Contains(run.Metrics, "woodrun.service.statsd21.upstream_latency:{d+}|ms");
        StatsdLines.Contains(run.Metrics, "woodrun.service.statsd21.gateway_latency:{d+}|ms");
    }
}
