using System.Net;
using System.Net.Sockets;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinUpstreamFailuresTests
{
    private const string Prefix = "upstream zipkin failures ";
    private const string UnroutableEndpoint = "http://192.0.2.1:1337/status/200";

    [Fact(DisplayName = Prefix + "times out if connection times out to upstream zipkin server")]
    public async Task Times_out_when_the_connection_times_out()
    {
        await using var zipkin = await StartAsync(UnroutableEndpoint, (10, 0, 0));

        Assert.Equal(HttpStatusCode.OK, (await zipkin.GetAsync("zipkin-upstream", "/status/200")).Status);

        Assert.True(await zipkin.Gateway.Logs.HasLineAsync("zipkin request failed: timeout"));
    }

    [Fact(DisplayName = Prefix + "times out if upstream zipkin server takes too long to respond")]
    public async Task Times_out_when_the_server_is_slow()
    {
        await using var slow = await ZipkinUpstream.StartHttpAsync();
        await using var zipkin = await StartAsync(ZipkinConfigs.HttpUrl(slow.Port, "/delay/1"), (0, 10, 10));

        Assert.Equal(HttpStatusCode.OK, (await zipkin.GetAsync("zipkin-upstream", "/status/200")).Status);

        Assert.True(await zipkin.Gateway.Logs.HasLineAsync("zipkin request failed: timeout"));
    }

    [Fact(DisplayName = Prefix + "connection refused if upstream zipkin server is not listening")]
    public async Task Reports_refused_connections()
    {
        await using var zipkin = await StartAsync(ZipkinConfigs.HttpUrl(ClosedPort(), "/status/200"), (2000, 5000, 5000));

        Assert.Equal(HttpStatusCode.OK, (await zipkin.GetAsync("zipkin-upstream", "/status/200")).Status);

        Assert.True(await zipkin.Gateway.Logs.HasLineAsync("zipkin request failed: connection refused"));
    }

    private static Task<ZipkinEnvironment> StartAsync(string endpoint, (int Connect, int Send, int Read) timeouts) =>
        ZipkinEnvironment.StartAsync((_, port) => ZipkinConfigs.Single(
            port,
            ZipkinConfigs.Plugin($$"""{"sample_ratio":1,"http_endpoint":"{{endpoint}}","default_header_type":"b3-single","connect_timeout":{{timeouts.Connect}},"send_timeout":{{timeouts.Send}},"read_timeout":{{timeouts.Read}}}"""),
            "zipkin-upstream"));

    private static int ClosedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
