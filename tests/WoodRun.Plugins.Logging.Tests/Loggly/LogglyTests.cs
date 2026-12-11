using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Logging.Tests.Support;

namespace WoodRun.Plugins.Logging.Tests.Loggly;

public sealed class LogglyTests
{
    private const string WarningAtInfo = """{"log_level":"info","successful_severity":"warning"}""";
    private const string InfoAtDebug = """{"log_level":"debug","timeout":2000,"successful_severity":"info"}""";
    private const string CritAtCrit = """{"log_level":"crit","successful_severity":"crit","client_errors_severity":"warning"}""";

    [Theory(DisplayName = "Plugin: loggly (log) logs to UDP when severity and log level allow it")]
    [InlineData(WarningAtInfo, 12)]
    [InlineData(InfoAtDebug, 14)]
    [InlineData(CritAtCrit, 10)]
    public async Task Logs_with_the_severity_priority(string settings, int priority)
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "logging.test", Plugin(server.Port, settings)));

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, "logging.test", "/request"));
        var frame = LogglyFrame.Parse(await server.NextAsync());

        Assert.Equal(priority, frame.Priority);
        Assert.Equal("127.0.0.1", frame.Json["client_ip"]!.GetValue<string>());
    }

    [Theory(DisplayName = "Plugin: loggly (log) logs to UDP when severity and log level allow it #grpc")]
    [InlineData(WarningAtInfo, 12)]
    [InlineData(InfoAtDebug, 14)]
    [InlineData(CritAtCrit, 10)]
    public async Task Logs_grpc_with_the_severity_priority(string settings, int priority)
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartGrpcAsync(tls: false);
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Grpc(upstream.Port, tls: false, "grpc_logging.test", Plugin(server.Port, settings), explicitProtocols: false));

        Assert.Equal("0", await ProxyRequests.GrpcAsync(gateway.Grpc, "grpc_logging.test"));
        var frame = LogglyFrame.Parse(await server.NextAsync());

        Assert.Equal(priority, frame.Priority);
        Assert.Equal("127.0.0.1", frame.Json["client_ip"]!.GetValue<string>());
    }

    [Theory(DisplayName = "Plugin: loggly (log) logs to UDP when severity and log level are default values")]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/status/200", HttpStatusCode.OK)]
    [InlineData("/status/401", HttpStatusCode.Unauthorized)]
    [InlineData("/status/500", HttpStatusCode.InternalServerError)]
    public async Task Logs_with_default_severities(string path, HttpStatusCode status)
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "logging3.test", Plugin(server.Port)));

        Assert.Equal(status, await ProxyRequests.GetAsync(gateway.Proxy, "logging3.test", path));
        var frame = LogglyFrame.Parse(await server.NextAsync());

        Assert.Equal(14, frame.Priority);
        Assert.Equal("127.0.0.1", frame.Json["client_ip"]!.GetValue<string>());
    }

    [Theory(DisplayName = "the response status picks the severity")]
    [InlineData("/status/404", 8 + 4)]
    [InlineData("/status/502", 8 + 1)]
    public async Task Response_status_picks_the_severity(string path, int priority)
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartHttpAsync();
        var settings = """{"log_level":"debug","client_errors_severity":"warning","server_errors_severity":"alert"}""";
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "logging.test", Plugin(server.Port, settings)));

        await ProxyRequests.GetAsync(gateway.Proxy, "logging.test", path);

        Assert.Equal(priority, LogglyFrame.Parse(await server.NextAsync()).Priority);
    }

    [Fact(DisplayName = "does not log when the severity is above the log level")]
    public async Task Skips_severities_above_the_log_level()
    {
        await using var server = DatagramLogServer.Udp();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await LoggingGateway.StartAsync(LoggingConfig.Http(upstream.Port, "logging2.test", Plugin(server.Port, CritAtCrit)));

        Assert.Equal(HttpStatusCode.NotFound, await ProxyRequests.GetAsync(gateway.Proxy, "logging2.test", "/status/404"));

        Assert.True(await server.NothingArrivesAsync());
    }

    internal static string Plugin(int port, string settings = "{}", string protocols = "")
    {
        var config = JsonNode.Parse(settings)!.AsObject();
        config["host"] = "127.0.0.1";
        config["port"] = port;
        config["key"] = "123456789";
        return LoggingConfig.Plugin("loggly", config.ToJsonString(), protocols);
    }
}
