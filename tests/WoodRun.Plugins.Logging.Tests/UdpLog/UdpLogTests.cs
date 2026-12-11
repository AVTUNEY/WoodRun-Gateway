using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Logging.Tests.Support;

namespace WoodRun.Plugins.Logging.Tests.UdpLog;

public sealed class UdpLogTests
{
    private const string Name = "udp-log";
    private const string Message = "echo, ping, pong. echo, ping, pong. echo, ping, pong.\n";

    [Fact(DisplayName = "Plugin: udp-log (log) logs proper latencies")]
    public async Task Logs_proper_latencies()
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "udp_logging.test", Plugin(server.Port)));

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, "udp_logging.test", "/delay/2"));

        LogAssertions.ProperLatencies(JsonNode.Parse(await server.NextAsync())!);
    }

    [Theory(DisplayName = "Plugin: udp-log (log) logs proper latencies (#grpc, #grpcs)")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Logs_proper_latencies_grpc(bool tls)
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartGrpcAsync(tls);
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Grpc(upstream.Port, tls, "udp_logging_grpc.test", Plugin(server.Port)));

        Assert.Equal("0", await ProxyRequests.GrpcAsync(tls ? gateway.Grpcs : gateway.Grpc, "udp_logging_grpc.test"));

        LogAssertions.ProperLatencies(JsonNode.Parse(await server.NextAsync())!);
    }

    [Fact(DisplayName = "Plugin: udp-log (log) logs to UDP")]
    public async Task Logs_to_udp()
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "udp_logging.test", Plugin(server.Port)));

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, "udp_logging.test", "/request"));
        var datagram = await server.NextAsync();

        Assert.EndsWith("}", datagram, StringComparison.Ordinal);
        var log = JsonNode.Parse(datagram)!;
        Assert.Equal("127.0.0.1", log["client_ip"]!.GetValue<string>());
        Assert.Equal("/request", log["request"]!["uri"]!.GetValue<string>());
        Assert.Equal(200, log["response"]!["status"]!.GetValue<int>());
    }

    [Theory(DisplayName = "Plugin: udp-log (log) logs to UDP (#grpc, #grpcs)")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Logs_to_udp_grpc(bool tls)
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartGrpcAsync(tls);
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Grpc(upstream.Port, tls, "udp_logging_grpc.test", Plugin(server.Port)));

        Assert.Equal("0", await ProxyRequests.GrpcAsync(tls ? gateway.Grpcs : gateway.Grpc, "udp_logging_grpc.test"));

        Assert.Equal("127.0.0.1", JsonNode.Parse(await server.NextAsync())!["client_ip"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: udp-log (log) #stream reports tcp streams")]
    public async Task Reports_tcp_streams()
    {
        await using var server = DatagramLogServer.Udp();
        await using var echo = new StreamEchoServer();
        var plugin = LoggingConfig.Plugin(Name, $$"""{"host":"127.0.0.1","port":{{server.Port}}}""", """
            "protocols":["tcp"],
            """);
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Stream(echo.Port, "tcp", plugin), LoggingConfig.StreamListen);

        Assert.Equal(Message, await ProxyRequests.StreamExchangeAsync(gateway.Stream("tcp"), Message));
        var datagram = await server.NextAsync();

        Assert.EndsWith("}", datagram, StringComparison.Ordinal);
        var session = JsonNode.Parse(datagram)!["session"]!;
        Assert.Equal(200, session["status"]!.GetValue<int>());
        Assert.Equal(Message.Length, session["sent"]!.GetValue<int>());
        Assert.Equal(Message.Length, session["received"]!.GetValue<int>());
    }

    private static string Plugin(int port) => LoggingConfig.Plugin(Name, $$"""{"host":"127.0.0.1","port":{{port}}}""");
}
