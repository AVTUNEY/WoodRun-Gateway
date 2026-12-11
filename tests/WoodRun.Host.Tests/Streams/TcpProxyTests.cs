using System.Net.Sockets;
using System.Text;

namespace WoodRun.Host.Tests.Streams;

public sealed class TcpProxyTests
{
    private const string Payload = "echo, ping, pong.\n";

    [Fact]
    public async Task Tcp_route_proxies_bytes_to_the_service()
    {
        await using var echo = new TcpEchoServer();
        await using var gateway = await TestGateway.StartAsync(Config(echo.Port), streamListen: "127.0.0.1:0");

        var reply = await ExchangeAsync(gateway, Payload);

        Assert.Equal(Payload, reply);
    }

    [Fact]
    public async Task Connection_without_a_route_is_closed()
    {
        await using var echo = new TcpEchoServer();
        await using var gateway = await TestGateway.StartAsync(Config(echo.Port, "10.10.10.10"), streamListen: "127.0.0.1:0");

        var reply = await ExchangeAsync(gateway, Payload);

        Assert.Equal("", reply);
        Assert.Equal(0, echo.Connections);
    }

    [Fact]
    public async Task Ip_restriction_closes_a_denied_connection_in_preread()
    {
        await using var echo = new TcpEchoServer();
        var config = Config(echo.Port) + """
            plugins:
            - name: ip-restriction
              protocols: [tcp]
              config:
                deny: [127.0.0.1]
            """;
        await using var gateway = await TestGateway.StartAsync(config, streamListen: "127.0.0.1:0");

        var reply = await ExchangeAsync(gateway, Payload);

        Assert.Equal("", reply);
        Assert.Equal(0, echo.Connections);
    }

    [Fact]
    public async Task Unreachable_service_closes_the_connection()
    {
        var closedPort = FreePort();
        await using var gateway = await TestGateway.StartAsync(Config(closedPort), streamListen: "127.0.0.1:0");

        var reply = await ExchangeAsync(gateway, Payload);

        Assert.Equal("", reply);
    }

    private static string Config(int upstreamPort, string source = "127.0.0.1") => $"""
        _format_version: "3.0"
        services:
        - name: echo
          url: tcp://127.0.0.1:{upstreamPort}
          retries: 1
          routes:
          - name: echo
            protocols: [tcp]
            sources:
            - ip: {source}
        """ + "\n";

    private static async Task<string> ExchangeAsync(TestGateway gateway, string payload)
    {
        var address = gateway.Host.StreamAddresses[0];
        using var client = new TcpClient();
        await client.ConnectAsync(address.Host, address.Port, TestContext.Current.CancellationToken);
        var stream = client.GetStream();
        await stream.WriteAsync(Encoding.UTF8.GetBytes(payload), TestContext.Current.CancellationToken);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            return await reader.ReadToEndAsync(timeout.Token);
        }
        catch (IOException)
        {
            return "";
        }
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        return ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
    }
}
