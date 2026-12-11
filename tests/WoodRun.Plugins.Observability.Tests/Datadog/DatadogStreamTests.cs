using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Datadog;

public sealed class DatadogStreamTests
{
    [Fact(DisplayName = "Plugin: datadog (log) #stream sends nil for the values a stream log does not have")]
    public async Task Logs_tcp_streams()
    {
        await using var server = new StatsdMetricServer();
        await using var echo = new StatsdStreamEchoServer();
        var plugin = StatsdDeclarative.Plugin("datadog", "{}", server.Port, """["tcp"]""");
        await using var gateway = await StatsdGateway.StartAsync(StatsdStreamConfig.Declarative(echo.Port, plugin), withStreams: true);

        Assert.Equal(StatsdStreamConfig.Message, await StatsdRequests.StreamExchangeAsync(gateway.Stream, StatsdStreamConfig.Message));
        var metrics = await server.CollectExactlyAsync(DatadogScenario.DefaultMetricsCount);

        const string Tags = "|#name:tcp-service,status:-,app:woodrun";
        StatsdLines.Contains(metrics, "woodrun.request.count:1|c" + Tags);
        StatsdLines.Contains(metrics, "woodrun.latency:nil|ms" + Tags);
        StatsdLines.Contains(metrics, "woodrun.request.size:nil|ms" + Tags);
        StatsdLines.Contains(metrics, "woodrun.response.size:nil|ms" + Tags);
        StatsdLines.Contains(metrics, "woodrun.upstream_latency:nil|ms" + Tags);
        StatsdLines.Contains(metrics, "woodrun.gateway_latency:{d+}|ms" + Tags);
    }
}
