using System.Net;
using WoodRun.Plugins.Logging.Tests.Support;

namespace WoodRun.Plugins.Logging.Tests.Loggly;

public sealed class LogglyFrameTests
{
    private const string Message = "echo, ping, pong.\n";

    [Fact(DisplayName = "the datagram is an RFC 5424 frame with the key, the tags and the serialized log")]
    public async Task Frames_the_log_entry()
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "logging.test", LogglyTests.Plugin(server.Port, """{"tags":["first","second"]}""")));
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, "logging.test", "/request"));
        var datagram = await server.NextAsync();
        var frame = LogglyFrame.Parse(datagram);

        Assert.Equal(gateway.Hostname, frame.Hostname);
        Assert.Equal("""[123456789@41058 tag="first" tag="second"]""", frame.StructuredData);
        Assert.InRange(frame.Timestamp, before, DateTimeOffset.UtcNow.AddSeconds(1));
        Assert.EndsWith("}", datagram, StringComparison.Ordinal);
        Assert.Equal("/request", frame.Json["request"]!["uri"]!.GetValue<string>());
    }

    [Fact(DisplayName = "the default tag is woodrun")]
    public async Task Uses_the_default_tag()
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "logging.test", LogglyTests.Plugin(server.Port)));

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, "logging.test", "/request"));

        Assert.Equal("""[123456789@41058 tag="woodrun"]""", LogglyFrame.Parse(await server.NextAsync()).StructuredData);
    }

    [Fact(DisplayName = "#stream sessions are logged with the successful severity")]
    public async Task Logs_stream_sessions()
    {
        await using var server = DatagramLogServer.Udp();
        await using var echo = new StreamEchoServer();
        var plugin = LogglyTests.Plugin(server.Port, """{"successful_severity":"notice","server_errors_severity":"crit"}""", """
            "protocols":["tcp"],
            """);
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Stream(echo.Port, "tcp", plugin), LoggingConfig.StreamListen);

        Assert.Equal(Message, await ProxyRequests.StreamExchangeAsync(gateway.Stream("tcp"), Message));
        var frame = LogglyFrame.Parse(await server.NextAsync());

        Assert.Equal(8 + 5, frame.Priority);
        Assert.Equal(200, frame.Json["session"]!["status"]!.GetValue<int>());
        Assert.Equal(Message.Length, frame.Json["session"]!["received"]!.GetValue<int>());
    }
}
