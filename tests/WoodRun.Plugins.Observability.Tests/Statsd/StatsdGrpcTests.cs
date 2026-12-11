using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdGrpcTests
{
    [Fact(DisplayName = "Plugin: statsd (log) metrics #grpc logs over UDP with default metrics")]
    public async Task Logs_default_metrics()
    {
        var metrics = await RunAsync(1, "{}", 8);

        StatsdLines.Contains(metrics, "woodrun.service.grpc_statsd1.request.count:1|c");
        StatsdLines.Contains(metrics, "woodrun.service.grpc_statsd1.latency:{d+}|ms");
        StatsdLines.Contains(metrics, "woodrun.service.grpc_statsd1.request.size:{d+}|c");
        StatsdLines.Contains(metrics, "woodrun.service.grpc_statsd1.status.200:1|c");
        StatsdLines.Contains(metrics, "woodrun.service.grpc_statsd1.response.size:{d+}|c");
        StatsdLines.Contains(metrics, "woodrun.service.grpc_statsd1.upstream_latency:{d*}|ms");
        StatsdLines.Contains(metrics, "woodrun.service.grpc_statsd1.gateway_latency:{d*}|ms");
        StatsdLines.Contains(metrics, $"woodrun.service.grpc_statsd1.workspace.{StatsdDeclarative.WorkspaceId}.status.200:1|c");
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics #grpc latency as gauge")]
    public async Task Logs_latency_as_gauge()
    {
        var metrics = await RunAsync(2, """{"metrics":[{"name":"latency","stat_type":"gauge","sample_rate":1}]}""", 1);

        StatsdLines.Matches("woodrun.service.grpc_statsd2.latency:{d+}|g", Assert.Single(metrics));
    }

    private static async Task<IReadOnlyList<string>> RunAsync(int index, string config, int count)
    {
        await using var server = new StatsdMetricServer();
        await using var upstream = await StatsdUpstream.StartGrpcAsync();
        var host = $"grpc_logging{index}.test";
        var route = $$"""{"id":"{{StatsdDeclarative.RouteId(index)}}","protocols":["grpc"],"hosts":["{{host}}"],"plugins":[{{StatsdDeclarative.Plugin("statsd", config, server.Port)}}]}""";
        var service = StatsdDeclarative.Service(StatsdDeclarative.ServiceId(index), $"grpc_statsd{index}", $"grpc://127.0.0.1:{upstream.Port}", route);
        await using var gateway = await StatsdGateway.StartAsync(StatsdDeclarative.Config(StatsdScenario.Username, StatsdScenario.CustomId, [service]));

        Assert.Equal("0", await StatsdRequests.GrpcAsync(gateway.Grpc, host));

        return await server.CollectExactlyAsync(count);
    }
}
