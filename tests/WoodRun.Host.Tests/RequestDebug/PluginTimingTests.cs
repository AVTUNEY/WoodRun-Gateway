using System.Net;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using WoodRun.Host.Hosting;

namespace WoodRun.Host.Tests.RequestDebug;

public sealed class PluginTimingTests
{
    private const string PluginId = "5ff4f178-c580-48e8-b7e2-4aab5f71715e";

    [Fact]
    public async Task Buffered_response_and_external_calls_are_timed_under_the_plugin_instance()
    {
        using var redis = new TcpListener(IPAddress.Loopback, 0);
        redis.Start();
        var pong = ReplyAsync(redis, TestContext.Current.CancellationToken);
        await using var upstream = await TestUpstream.StartAsync(HttpProtocols.Http1, false, static app => app.Run(static context => context.Response.WriteAsync("ok")));
        var address = new Uri($"http://127.0.0.1:{upstream.Port}");
        using var certificate = TestCertificates.Create("localhost", false).Certificate;
        await using var secure = await TestUpstream.StartAsync(HttpProtocols.Http1, certificate, false, static app => app.Run(static context => context.Response.WriteAsync("ok")));
        using var transport = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, peer, _, _) => certificate.Equals(peer) };
        using var independent = new HttpMessageInvoker(transport, disposeHandler: false);
        var secureAddress = new Uri($"https://localhost:{secure.Port}");
        var redisPort = ((IPEndPoint)redis.LocalEndpoint).Port;
        var plugins = new GatewayPlugins([new TimingProbeDefinition(address, redisPort, new SocketProbe(independent, secureAddress, redisPort))]);
        var config = $$"""
            {"_format_version":"3.0","services":[{"name":"s","url":"{{address}}","routes":[{"name":"r","paths":["/"]}]}],
             "plugins":[{"id":"{{PluginId}}","name":"timing-probe"}]}
            """;
        await using var gateway = await TestGateway.StartAsync(config, plugins: plugins, loadedPlugins: TimingProbeDefinition.PluginName);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-WoodRun-Request-Debug", "*");
        using var response = await gateway.Proxy.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("2", Assert.Single(response.Headers.GetValues("X-Probe-Body-Length")));
        await pong.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        var root = JsonNode.Parse(Assert.Single(response.Headers.GetValues("X-WoodRun-Request-Debug-Output")))!["child"]!;
        var access = root["access"]!["child"]!["plugins"]!["child"]!["timing-probe"]!["child"]![PluginId]!["child"]!;
        CheckSocketOperations(access, secureAddress, redisPort);
        Assert.NotNull(access["redis"]!["total_time"]);
        Assert.NotNull(access["external_http"]!["child"]![address.GetLeftPart(UriPartial.Authority)]!["child"]!["http_request"]!["total_time"]);
        CheckBufferedPhases(root);
    }

    private static void CheckSocketOperations(JsonNode access, Uri secureAddress, int redisPort)
    {
        var redis = access["redis"]!["child"]!["connections"]!["child"]![$"tcp://127.0.0.1:{redisPort}"]!;
        Assert.NotNull(redis["child"]!["connect"]!["total_time"]);
        var udp = access["connections"]!["child"]![$"udp://127.0.0.1:{redisPort}"]!;
        Assert.NotNull(udp["child"]!["setpeername"]!["total_time"]);
        var http = access["external_http"]!["child"]![secureAddress.GetLeftPart(UriPartial.Authority)]!["child"]!;
        Assert.NotNull(http["http_request"]!["total_time"]);
        var connection = http["connections"]!["child"]![$"tcp://localhost:{secureAddress.Port}"]!["child"]!;
        Assert.NotNull(connection["connect"]!["total_time"]);
        var handshake = connection["sslhandshake"]!;
        Assert.NotNull(handshake["total_time"]);
        Assert.Equal("localhost", handshake["sni"]!.GetValue<string>());
        Assert.False(handshake["attempt_reuse_session"]!.GetValue<bool>());
    }

    private static void CheckBufferedPhases(JsonNode root)
    {
        var buffered = root["response"]!["child"]!;
        foreach (var phase in new[] { "balancer", "header_filter", "body_filter" })
        {
            Assert.NotNull(buffered[phase]!["total_time"]);
        }

        Assert.NotNull(buffered["plugins"]!["child"]!["timing-probe"]!["child"]![PluginId]!["total_time"]);
    }

    private static async Task ReplyAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = connection.GetStream();
        var expected = "*1\r\n$4\r\nPING\r\n"u8.ToArray();
        var request = new byte[expected.Length];
        await stream.ReadExactlyAsync(request, cancellationToken);
        Assert.Equal(expected, request);
        await stream.WriteAsync("+PONG\r\n"u8.ToArray(), cancellationToken);
    }
}
