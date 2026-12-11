using WoodRun.Plugins.Observability.Statsd;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdStreamTests
{
    private const string ProtocolsTcp = """["tcp"]""";

    [Fact(DisplayName = "Plugin: statsd (log) #stream sends no metrics because the handler fails on the stream log")]
    public async Task Sends_nothing_for_tcp_streams()
    {
        await using var server = new StatsdMetricServer();
        await using var echo = new StatsdStreamEchoServer();
        var plugin = StatsdDeclarative.Plugin("statsd", """{"queue":{"max_retry_time":0}}""", server.Port, ProtocolsTcp);
        await using var gateway = await StatsdGateway.StartAsync(StatsdStreamConfig.Declarative(echo.Port, plugin), withStreams: true);

        Assert.Equal(StatsdStreamConfig.Message, await StatsdRequests.StreamExchangeAsync(gateway.Stream, StatsdStreamConfig.Message));

        Assert.True(await server.NothingArrivesAsync());
    }

    [Fact(DisplayName = "Plugin: statsd (log) #stream entries fail the batch with the error of indexing the missing request")]
    public void Stream_entries_fail_the_batch()
    {
        var writer = new StatsdMetricWriter(new StatsdConfig { Metrics = [new StatsdMetricConfig { Name = "request_count", StatType = "counter", SampleRate = 1 }] }, "node");
        var logger = new StatsdLogger("woodrun", 0, false, static _ => { });
        var entry = new MetricsLogEntry { WorkspaceId = StatsdDeclarative.WorkspaceId, HasLatencies = true, GatewayLatency = 1 };

        Assert.Equal("attempt to index field 'request' (a nil value)", writer.Write(entry, logger));
        Assert.Empty(logger.Sent);
    }

    [Fact(DisplayName = "Plugin: statsd (log) #stream a failing entry keeps what was sent before it and drops the buffered packet")]
    public void Failing_entry_drops_the_buffered_packet()
    {
        var config = new StatsdConfig { Metrics = [new StatsdMetricConfig { Name = "request_count", StatType = "counter", SampleRate = 1 }] };
        var writer = new StatsdMetricWriter(config, "node");
        var logger = new StatsdLogger("woodrun", 50, false, static _ => { });
        var http = new MetricsLogEntry { WorkspaceId = "ws", HasRequest = true, HasResponse = true, HasLatencies = true, Status = 200 };
        var stream = new MetricsLogEntry { WorkspaceId = "ws", HasLatencies = true };

        Assert.Null(writer.Write(http, logger));
        Assert.Null(writer.Write(http, logger));
        Assert.NotNull(writer.Write(stream, logger));

        Assert.Equal(["woodrun.global.unmatched.request.count:1|c"], logger.Sent);
    }
}
