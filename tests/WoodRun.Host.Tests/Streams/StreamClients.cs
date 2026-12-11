using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace WoodRun.Host.Tests.Streams;

internal static class StreamClients
{
    public static async Task<(string Reply, string? ServerCertificate)> TlsExchangeAsync(Uri address, string serverName, string payload)
    {
        var token = TestContext.Current.CancellationToken;
        using var client = new TcpClient();
        await client.ConnectAsync(address.Host, address.Port, token);
        await using var tls = new SslStream(client.GetStream(), leaveInnerStreamOpen: false, static (_, certificate, _, _) => certificate is not null);
        await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = serverName }, token);
        var certificate = tls.RemoteCertificate?.Subject;
        await tls.WriteAsync(Encoding.UTF8.GetBytes(payload), token);
        using var reader = new StreamReader(tls, Encoding.UTF8);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        return (await reader.ReadToEndAsync(timeout.Token), certificate);
    }

    public static async Task<string> UdpExchangeAsync(Uri address, string payload)
    {
        var token = TestContext.Current.CancellationToken;
        using var client = new UdpClient(address.Host, address.Port);
        await client.SendAsync(Encoding.UTF8.GetBytes(payload), token);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var received = await client.ReceiveAsync(timeout.Token);
        return Encoding.UTF8.GetString(received.Buffer);
    }

    public static Uri Address(TestGateway gateway, string scheme) =>
        gateway.Host.StreamAddresses.First(address => address.Scheme == scheme);
}
