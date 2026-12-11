using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Core;
using WoodRun.Core.Snapshots;
using WoodRun.Proxy.Pipeline;
using WoodRun.Proxy.Snapshots;
using WoodRun.Proxy.Timing;

namespace WoodRun.Proxy.Tests.Timing;

public sealed class RequestTimingTests
{
    private const string OutputHeader = "X-WoodRun-Request-Debug-Output";
    private const string LogMarker = " output: ";

    [Fact]
    public void Header_and_log_separate_time_to_first_byte_from_streaming()
    {
        var exchange = Exchange();
        var timing = new RequestTiming(exchange.RequestId, true, true, null);
        var start = Stopwatch.GetTimestamp();
        exchange.Proxied = true;
        exchange.UpstreamStartedAt = start;
        exchange.UpstreamHeadersAt = start + Stopwatch.Frequency / 4;
        timing.WriteHeader(exchange);
        var header = JsonNode.Parse(exchange.Context.Response.Headers[OutputHeader].ToString())!;
        var upstream = header["child"]!["upstream"]!;
        Assert.Equal(250, upstream["total_time"]!.GetValue<long>());
        Assert.Equal(250, upstream["child"]!["time_to_first_byte"]!["total_time"]!.GetValue<long>());
        Assert.Null(upstream["child"]!["streaming"]);

        var logger = new RequestDebugLogger();
        timing.WriteLog(exchange, logger, start + Stopwatch.Frequency * 65 / 100);
        var output = JsonNode.Parse(Assert.Single(logger.Messages).Split(LogMarker)[1])!;
        upstream = output["child"]!["upstream"]!;
        Assert.Equal(650, upstream["total_time"]!.GetValue<long>());
        Assert.Equal(250, upstream["child"]!["time_to_first_byte"]!["total_time"]!.GetValue<long>());
        Assert.Equal(400, upstream["child"]!["streaming"]!["total_time"]!.GetValue<long>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Large_header_is_limited_for_remote_clients_and_logs_can_be_reassembled(bool loopback)
    {
        var exchange = Exchange();
        var timing = new RequestTiming(exchange.RequestId, loopback, loopback, null);
        timing.Enter("access");
        var names = Enumerable.Range(0, 75).Select(index => $"plugin-{index}-with-a-long-tracing-name").ToArray();
        foreach (var name in names)
        {
            timing.Enter(name);
            timing.Leave();
        }

        timing.Leave();
        timing.WriteHeader(exchange);
        var header = JsonNode.Parse(exchange.Context.Response.Headers[OutputHeader].ToString())!;
        Assert.Equal(exchange.RequestId, header["request_id"]!.GetValue<string>());
        Assert.Equal(!loopback, header["truncated"]?.GetValue<bool>() ?? false);
        Assert.Equal(loopback, header["child"] is not null);

        var logger = new RequestDebugLogger();
        timing.WriteLog(exchange, logger, Stopwatch.GetTimestamp());
        Assert.True(logger.Messages.Count > 1);
        var parts = new StringBuilder();
        for (var index = 0; index < logger.Messages.Count; index++)
        {
            Assert.Contains($"parts: {index + 1}/{logger.Messages.Count}", logger.Messages[index], StringComparison.Ordinal);
            var part = logger.Messages[index].Split(LogMarker)[1];
            Assert.InRange(Encoding.UTF8.GetByteCount(part), 1, 3072);
            parts.Append(part);
        }

        var full = JsonNode.Parse(parts.ToString())!;
        Assert.Equal(exchange.RequestId, full["request_id"]!.GetValue<string>());
        Assert.Equal(names.Order(), full["child"]!["access"]!["child"]!.AsObject().Select(pair => pair.Key).Order());
    }

    private static ProxyExchange Exchange()
    {
        var snapshot = new ProxySnapshotProvider(new ConfigSnapshotStore(ConfigSnapshot.Empty), RouterFlavor.TraditionalCompatible, new()).Current;
        return new ProxyExchange(new DefaultHttpContext(), new ProxyOptions { ServerToken = "woodrun" }, snapshot);
    }
}
