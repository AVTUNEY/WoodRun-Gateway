using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Logging.Tests.Support;

namespace WoodRun.Plugins.Logging.Tests.TcpLog;

public sealed class TcpLogTests
{
    private const string Name = "tcp-log";
    private const string TlsServerName = "tcp-log-server.test";

    [Fact(DisplayName = "Plugin: tcp-log (log) logs to TCP")]
    public async Task Logs_to_tcp()
    {
        await using var server = new TcpLogServer();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "tcp_logging.test", Plugin(server.Port)));

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, "tcp_logging.test", "/request"));
        var line = await server.NextAsync();

        Assert.EndsWith("}\n", line, StringComparison.Ordinal);
        var log = JsonNode.Parse(line)!;
        Assert.Equal("127.0.0.1", log["client_ip"]!.GetValue<string>());
        Assert.Null(log["request"]!["tls"]);
    }

    [Fact(DisplayName = "Plugin: tcp-log (log) logs to TCP (#grpc)")]
    public async Task Logs_to_tcp_grpc()
    {
        await using var server = new TcpLogServer();
        await using var upstream = await MockUpstream.StartGrpcAsync(tls: false);
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Grpc(upstream.Port, tls: false, "tcp_logging_grpc.test", Plugin(server.Port)));

        Assert.Equal("0", await ProxyRequests.GrpcAsync(gateway.Grpc, "tcp_logging_grpc.test"));
        var log = JsonNode.Parse(await server.NextAsync())!;

        Assert.Equal("127.0.0.1", log["client_ip"]!.GetValue<string>());
        Assert.Equal("grpc-service", log["service"]!["name"]!.GetValue<string>());
        Assert.Null(log["request"]!["tls"]);
    }

    [Fact(DisplayName = "Plugin: tcp-log (log) logs proper latencies")]
    public async Task Logs_proper_latencies()
    {
        await using var server = new TcpLogServer();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "tcp_logging.test", Plugin(server.Port)));

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, "tcp_logging.test", "/delay/1"));

        LogAssertions.ProperLatencies(JsonNode.Parse(await server.NextAsync())!);
    }

    [Theory(DisplayName = "Plugin: tcp-log (log) logs proper latencies (#grpc, #grpcs)")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Logs_proper_latencies_grpc(bool tls)
    {
        await using var server = new TcpLogServer();
        await using var upstream = await MockUpstream.StartGrpcAsync(tls);
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Grpc(upstream.Port, tls, "tcp_logging_grpc.test", Plugin(server.Port)));

        Assert.Equal("0", await ProxyRequests.GrpcAsync(tls ? gateway.Grpcs : gateway.Grpc, "tcp_logging_grpc.test"));
        var log = JsonNode.Parse(await server.NextAsync())!;

        Assert.Equal(tls ? "grpcs" : "grpc", log["service"]!["protocol"]!.GetValue<string>());
        LogAssertions.ProperLatencies(log);
    }

    [Fact(DisplayName = "Plugin: tcp-log (log) performs a TLS handshake on the remote TCP server")]
    public async Task Performs_tls_handshake()
    {
        await using var server = new TcpLogServer(TestCertificates.Create(TlsServerName));
        await using var upstream = await MockUpstream.StartHttpAsync();
        var config = $$"""{"host":"127.0.0.1","port":{{server.Port}},"tls":true,"tls_sni":"{{TlsServerName}}"}""";
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "tcp_logging_tls.test", LoggingConfig.Plugin(Name, config)));

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, "tcp_logging_tls.test", "/request"));
        var line = await server.NextAsync();

        Assert.EndsWith("\n", line, StringComparison.Ordinal);
        Assert.Equal("127.0.0.1", JsonNode.Parse(line)!["client_ip"]!.GetValue<string>());
        Assert.Equal(TlsServerName, server.ServerName);
    }

    [Fact(DisplayName = "Plugin: tcp-log (log) logs TLS info")]
    public async Task Logs_tls_info()
    {
        await using var server = new TcpLogServer();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "tcp_logging.test", Plugin(server.Port)));

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.ProxySsl, "tcp_logging.test", "/request"));
        var tls = JsonNode.Parse(await server.NextAsync())!["request"]!["tls"]!;

        Assert.Equal(LogAssertions.ServerTlsVersion, tls["version"]!.GetValue<string>());
        Assert.IsType<string>(tls["cipher"]!.GetValue<string>());
        Assert.Equal("NONE", tls["client_verify"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: tcp-log (log) TLS client_verify can be overwritten", Skip = "Requires the post-function plugin to override TLS client verification (deviation D2)")]
    public void Client_verify_can_be_overwritten()
    {
    }

    [Fact(DisplayName = "Plugin: tcp-log (log) logs TLS info (#grpcs)")]
    public async Task Logs_tls_info_grpcs()
    {
        await using var server = new TcpLogServer();
        await using var upstream = await MockUpstream.StartGrpcAsync(tls: true);
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Grpc(upstream.Port, tls: true, "tcp_logging_grpcs.test", Plugin(server.Port)));

        Assert.Equal("0", await ProxyRequests.GrpcAsync(gateway.Grpcs, "tcp_logging_grpcs.test"));
        var log = JsonNode.Parse(await server.NextAsync())!;

        Assert.Equal("grpcs", log["service"]!["protocol"]!.GetValue<string>());
        Assert.Matches("^TLSv1.[23]$", log["request"]!["tls"]!["version"]!.GetValue<string>());
        Assert.IsType<string>(log["request"]!["tls"]!["cipher"]!.GetValue<string>());
        Assert.Equal("NONE", log["request"]!["tls"]!["client_verify"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: tcp-log (log) tries field encoded as JSON array instead of object #6390")]
    public async Task Tries_is_an_empty_array_on_early_termination()
    {
        await using var server = new TcpLogServer();
        await using var upstream = await MockUpstream.StartHttpAsync();
        var termination = LoggingConfig.Plugin("request-termination", """{"status_code":200,"content_type":"text/plain","body":"hello!"}""");
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "early_termination.example.test", Plugin(server.Port), termination));

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, "early_termination.example.test", "/request"));

        Assert.Contains("\"tries\":[]", await server.NextAsync(), StringComparison.Ordinal);
    }

    private static string Plugin(int port) => LoggingConfig.Plugin(Name, $$"""{"host":"127.0.0.1","port":{{port}}}""");
}
