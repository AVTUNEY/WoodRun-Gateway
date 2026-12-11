using System.Text.Json.Nodes;
using WoodRun.Plugins.Logging.Tests.Support;

namespace WoodRun.Plugins.Logging.Tests.TcpLog;

public sealed class TcpLogStreamTests
{
    private const string Message = "echo, ping, pong. echo, ping, pong. echo, ping, pong.\n";

    [Fact(DisplayName = "Plugin: tcp-log (log) #stream reports tcp streams")]
    public async Task Reports_tcp_streams()
    {
        await using var server = new TcpLogServer();
        await using var echo = new StreamEchoServer();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Stream(echo.Port, "tcp", Plugin(server.Port)), LoggingConfig.StreamListen);

        Assert.Equal(Message, await ProxyRequests.StreamExchangeAsync(gateway.Stream("tcp"), Message));
        var line = await server.NextAsync();

        Assert.EndsWith("}\n", line, StringComparison.Ordinal);
        var log = JsonNode.Parse(line)!;
        Assert.Equal("127.0.0.1", log["client_ip"]!.GetValue<string>());
        Assert.IsType<JsonObject>(log["latencies"]);
        Assert.Equal(200, log["session"]!["status"]!.GetValue<int>());
        Assert.Equal(Message.Length, log["session"]!["sent"]!.GetValue<int>());
        Assert.Equal(Message.Length, log["session"]!["received"]!.GetValue<int>());
        Assert.True(log["started_at"]!.GetValue<double>() > 0);
        Assert.IsType<JsonObject>(log["route"]);
        Assert.IsType<JsonObject>(log["service"]);
        Assert.IsType<JsonArray>(log["tries"]);
        Assert.IsType<JsonObject>(log["upstream"]);
    }

    [Fact(DisplayName = "Plugin: tcp-log (log) #stream reports tls streams")]
    public async Task Reports_tls_streams()
    {
        await using var server = new TcpLogServer();
        await using var echo = new StreamEchoServer(TestCertificates.Create("stream-upstream.test"));
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Stream(echo.Port, "tls", Plugin(server.Port)), LoggingConfig.StreamListen);

        Assert.Equal(Message, await ProxyRequests.StreamExchangeAsync(gateway.Stream("tls"), Message, "this-is-needed.test"));
        var tls = JsonNode.Parse(await server.NextAsync())!["session"]!["tls"]!;

        Assert.IsType<string>(tls["cipher"]!.GetValue<string>());
        Assert.Equal("NONE", tls["client_verify"]!.GetValue<string>());
        Assert.IsType<string>(tls["version"]!.GetValue<string>());
    }

    private static string Plugin(int port) =>
        LoggingConfig.Plugin("tcp-log", $$"""{"host":"127.0.0.1","port":{{port}}}""", """
            "protocols":["tcp","tls"],
            """);
}
