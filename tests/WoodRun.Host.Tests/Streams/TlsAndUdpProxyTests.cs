namespace WoodRun.Host.Tests.Streams;

public sealed class TlsAndUdpProxyTests
{
    private const string ServerName = "stream.example.test";
    private const string Payload = "echo, ping, pong.\n";

    [Fact]
    public async Task Tls_route_terminates_with_the_sni_certificate()
    {
        await using var echo = new TcpEchoServer();
        var (_, certificatePem, keyPem) = TestCertificates.Create(ServerName, authority: false);
        var config = Certificate(certificatePem, keyPem) + Service($"tcp://127.0.0.1:{echo.Port}", "tls");
        await using var gateway = await TestGateway.StartAsync(config, streamListen: "127.0.0.1:0 ssl");

        var (reply, certificate) = await StreamClients.TlsExchangeAsync(StreamClients.Address(gateway, "tls"), ServerName, Payload);

        Assert.Equal(Payload, reply);
        Assert.Equal("CN=" + ServerName, certificate);
    }

    [Fact]
    public async Task Tls_passthrough_route_forwards_the_handshake_to_the_service()
    {
        var (upstreamCertificate, _, _) = TestCertificates.Create("upstream.example.test", authority: false);
        await using var echo = new TlsEchoServer(upstreamCertificate);
        await using var gateway = await TestGateway.StartAsync("_format_version: \"3.0\"\n" + Service($"tcp://127.0.0.1:{echo.Port}", "tls_passthrough"), streamListen: "127.0.0.1:0 ssl");

        var (reply, certificate) = await StreamClients.TlsExchangeAsync(StreamClients.Address(gateway, "tls"), ServerName, Payload);

        Assert.Equal($"sni={ServerName};{Payload}", reply);
        Assert.Equal("CN=upstream.example.test", certificate);
    }

    [Fact]
    public async Task Udp_route_relays_datagrams_both_ways()
    {
        await using var echo = new UdpEchoServer();
        var config = $"""
            _format_version: "3.0"
            services:
            - name: udp-echo
              url: udp://127.0.0.1:{echo.Port}
              routes:
              - name: udp
                protocols: [udp]
                sources:
                - ip: 127.0.0.1
            """ + "\n";
        await using var gateway = await TestGateway.StartAsync(config, streamListen: "127.0.0.1:0 udp");

        var reply = await StreamClients.UdpExchangeAsync(StreamClients.Address(gateway, "udp"), Payload);

        Assert.Equal(Payload, reply);
    }

    private static string Service(string url, string protocol) => $"""
        services:
        - name: secure-echo
          url: {url}
          routes:
          - name: by-sni
            protocols: [{protocol}]
            snis: [{ServerName}]
        """ + "\n";

    private static string Certificate(string certificatePem, string keyPem) =>
        "_format_version: \"3.0\"\ncertificates:\n- cert: |\n" + Indent(certificatePem) + "  key: |\n" + Indent(keyPem) + "  snis:\n  - name: " + ServerName + "\n";

    private static string Indent(string pem) => string.Concat(pem.Trim().Split('\n').Select(static line => "    " + line + "\n"));
}
