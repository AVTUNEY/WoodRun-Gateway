using System.Net;
using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace WoodRun.Host.Tests;

public sealed class ProtocolProxyTests
{
    [Fact]
    public async Task WebSockets_are_proxied_both_ways()
    {
        await using var upstream = await TestUpstream.StartAsync(HttpProtocols.Http1, tls: false, static app =>
        {
            app.UseWebSockets();
            app.Run(EchoWebSocketAsync);
        });
        await using var gateway = await TestGateway.StartAsync(Config("http", upstream.Port, "/ws", "[http]"));
        using var client = new ClientWebSocket();
        var address = new UriBuilder(gateway.Host.ProxyAddresses[0]) { Scheme = "ws", Path = "/ws" }.Uri;

        await client.ConnectAsync(address, TestContext.Current.CancellationToken);
        await client.SendAsync(Encoding.UTF8.GetBytes("hello"), WebSocketMessageType.Text, true, TestContext.Current.CancellationToken);
        var buffer = new byte[64];
        var received = await client.ReceiveAsync(buffer, TestContext.Current.CancellationToken);

        Assert.Equal("hello", Encoding.UTF8.GetString(buffer, 0, received.Count));
    }

    [Fact]
    public async Task Grpc_requests_reach_an_http2_upstream_with_trailers()
    {
        await using var upstream = await TestUpstream.StartAsync(HttpProtocols.Http2, tls: false, static app => app.Run(static async context =>
        {
            context.Response.ContentType = "application/grpc";
            context.Response.AppendTrailer("grpc-status", "0");
            await context.Response.Body.WriteAsync(new byte[] { 0, 0, 0, 0, 0 }, context.RequestAborted);
        }));
        await using var gateway = await TestGateway.StartAsync(Config("grpc", upstream.Port, "/pkg.Service", "[grpc]"), "127.0.0.1:0, 127.0.0.1:0 http2");
        using var client = new HttpClient();

        using var response = await client.SendAsync(GrpcRequest(gateway.Host.ProxyAddresses[1], "application/grpc"), TestContext.Current.CancellationToken);
        var payload = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{response.StatusCode} {response.Headers} {payload}");
        Assert.Equal("0", response.TrailingHeaders.GetValues("grpc-status").Single());
    }

    [Fact]
    public async Task Grpc_routes_reject_other_content_types()
    {
        await using var gateway = await TestGateway.StartAsync(Config("grpc", 1, "/pkg.Service", "[grpc]"), "127.0.0.1:0, 127.0.0.1:0 http2");
        using var client = new HttpClient();

        using var response = await client.SendAsync(GrpcRequest(gateway.Host.ProxyAddresses[1], "application/json"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Theory]
    [InlineData("/missing/Call", HttpStatusCode.NotFound, "5", "NotFound")]
    [InlineData("/pkg.Service/Call", HttpStatusCode.BadGateway, "13", "An invalid response was received from the upstream server")]
    public async Task Grpc_errors_carry_grpc_status_headers(string path, HttpStatusCode status, string grpcStatus, string grpcMessage)
    {
        await using var gateway = await TestGateway.StartAsync(Config("grpc", 1, "/pkg.Service", "[grpc]"), "127.0.0.1:0, 127.0.0.1:0 http2");
        using var client = new HttpClient();
        using var request = GrpcRequest(gateway.Host.ProxyAddresses[1], "application/grpc");
        request.RequestUri = new Uri(gateway.Host.ProxyAddresses[1], path);

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(grpcStatus, response.Headers.GetValues("grpc-status").Single());
        Assert.Equal(grpcMessage, response.Headers.GetValues("grpc-message").Single());
    }

    [Fact]
    public async Task Https_services_are_reached_over_tls()
    {
        await using var upstream = await TestUpstream.StartAsync(HttpProtocols.Http1, tls: true, static app => app.Run(static context => context.Response.WriteAsync(context.Request.IsHttps ? "tls" : "plain")));
        await using var gateway = await TestGateway.StartAsync(Config("https", upstream.Port, "/secure", "[http]"));

        var body = await gateway.Proxy.GetStringAsync("/secure", TestContext.Current.CancellationToken);

        Assert.Equal("tls", body);
    }

    private static string Config(string scheme, int port, string path, string protocols) => $$"""
        {"_format_version":"3.0","services":[{"name":"svc","url":"{{scheme}}://127.0.0.1:{{port}}","routes":[{"name":"r","protocols":{{protocols}},"paths":["{{path}}"]}]}]}
        """;

    private static HttpRequestMessage GrpcRequest(Uri proxy, string contentType)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, new Uri(proxy, "/pkg.Service/Call"))
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new ByteArrayContent([0, 0, 0, 0, 0]),
        };
        request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        return request;
    }

    private static async Task EchoWebSocketAsync(HttpContext context)
    {
        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var buffer = new byte[64];
        var received = await socket.ReceiveAsync(buffer, context.RequestAborted);
        await socket.SendAsync(buffer.AsMemory(0, received.Count), WebSocketMessageType.Text, true, context.RequestAborted);
        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, context.RequestAborted);
    }
}
