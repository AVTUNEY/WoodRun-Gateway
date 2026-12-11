using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Logging.Tests.Support;

namespace WoodRun.Plugins.Logging.Tests.Syslog;

public sealed class SyslogTests
{
    private const string UuidHeader = "sys-log-uuid";

    [Theory(DisplayName = "Plugin: syslog (log) logs to syslog if log_level is lower or the same")]
    [InlineData("logging.test", "info")]
    [InlineData("logging3.test", "warning")]
    public async Task Logs_when_severity_is_within_log_level(string host, string logLevel)
    {
        await using var syslog = DatagramLogServer.Unix();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await StartAsync(syslog, LoggingConfig.Http(upstream.Port, host, Plugin(logLevel)));
        var uuid = Guid.NewGuid().ToString();

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, host, "/request", (UuidHeader, uuid)));
        var message = SyslogMessage.Parse(await syslog.NextAsync());

        Assert.Equal(uuid, message.Json["request"]!["headers"]![UuidHeader]!.GetValue<string>());
        Assert.Equal(12, message.Priority);
        Assert.Equal(Environment.ProcessId, message.ProcessId);
    }

    [Fact(DisplayName = "Plugin: syslog (log) does not log to syslog if log_level is higher")]
    public async Task Skips_when_severity_is_above_log_level()
    {
        await using var syslog = DatagramLogServer.Unix();
        await using var upstream = await MockUpstream.StartHttpAsync();
        await using var gateway = await StartAsync(syslog, LoggingConfig.Http(upstream.Port, "logging2.test", Plugin("err")));

        Assert.Equal(HttpStatusCode.OK, await ProxyRequests.GetAsync(gateway.Proxy, "logging2.test", "/request", (UuidHeader, Guid.NewGuid().ToString())));

        Assert.True(await syslog.NothingArrivesAsync());
    }

    [Theory(DisplayName = "Plugin: syslog (log) logs to syslog if log_level is lower or the same #grpc")]
    [InlineData("grpc_logging.test", "info")]
    [InlineData("grpc_logging3.test", "warning")]
    public async Task Logs_grpc_when_severity_is_within_log_level(string host, string logLevel)
    {
        await using var syslog = DatagramLogServer.Unix();
        await using var upstream = await MockUpstream.StartGrpcAsync(tls: false);
        await using var gateway = await StartAsync(syslog, LoggingConfig.Grpc(upstream.Port, tls: false, host, Plugin(logLevel), explicitProtocols: false));
        var uuid = Guid.NewGuid().ToString();

        Assert.Equal("0", await ProxyRequests.GrpcAsync(gateway.Grpc, host, (UuidHeader, uuid)));
        var message = SyslogMessage.Parse(await syslog.NextAsync());

        Assert.Equal(uuid, message.Json["request"]!["headers"]![UuidHeader]!.GetValue<string>());
        Assert.Equal(12, message.Priority);
    }

    [Fact(DisplayName = "Plugin: syslog (log) does not log to syslog if log_level is higher #grpc")]
    public async Task Skips_grpc_when_severity_is_above_log_level()
    {
        await using var syslog = DatagramLogServer.Unix();
        await using var upstream = await MockUpstream.StartGrpcAsync(tls: false);
        await using var gateway = await StartAsync(syslog, LoggingConfig.Grpc(upstream.Port, tls: false, "grpc_logging2.test", Plugin("err"), explicitProtocols: false));

        Assert.Equal("0", await ProxyRequests.GrpcAsync(gateway.Grpc, "grpc_logging2.test", (UuidHeader, Guid.NewGuid().ToString())));

        Assert.True(await syslog.NothingArrivesAsync());
    }

    [Theory(DisplayName = "the response status picks the severity and the facility sets the priority")]
    [InlineData("/request", "user", 8 + 7)]
    [InlineData("/status/404", "local3", (19 * 8) + 4)]
    [InlineData("/status/503", "kern", 2)]
    [InlineData("/status/500", "authpriv", (10 * 8) + 2)]
    public async Task Status_and_facility_set_the_priority(string path, string facility, int priority)
    {
        await using var syslog = DatagramLogServer.Unix();
        await using var upstream = await MockUpstream.StartHttpAsync();
        var config = $$"""{"log_level":"debug","successful_severity":"debug","client_errors_severity":"warning","server_errors_severity":"crit","facility":"{{facility}}"}""";
        await using var gateway = await StartAsync(syslog, LoggingConfig.Http(upstream.Port, "facility.test", LoggingConfig.Plugin("syslog", config)));

        await ProxyRequests.GetAsync(gateway.Proxy, "facility.test", path);

        Assert.Equal(priority, SyslogMessage.Parse(await syslog.NextAsync()).Priority);
    }

    [Fact(DisplayName = "#stream sessions are not logged to syslog")]
    public async Task Stream_sessions_are_not_logged()
    {
        const string message = "echo, ping, pong.\n";
        await using var syslog = DatagramLogServer.Unix();
        await using var echo = new StreamEchoServer();
        var plugin = LoggingConfig.Plugin("syslog", """{"log_level":"debug","successful_severity":"emerg"}""", """
            "protocols":["tcp"],
            """);
        await using var gateway = await StartAsync(syslog, LoggingConfig.Stream(echo.Port, "tcp", plugin), LoggingConfig.StreamListen);

        Assert.Equal(message, await ProxyRequests.StreamExchangeAsync(gateway.Stream("tcp"), message));

        Assert.True(await syslog.NothingArrivesAsync());
    }

    private static Task<LoggingGateway> StartAsync(DatagramLogServer syslog, string config, string streamListen = "off") =>
        LoggingGateway.StartAsync(config, streamListen, syslog.SocketPath);

    private static string Plugin(string logLevel) => LoggingConfig.Plugin("syslog", $$"""
        {"log_level":"{{logLevel}}","successful_severity":"warning","client_errors_severity":"warning","server_errors_severity":"warning"}
        """);
}
