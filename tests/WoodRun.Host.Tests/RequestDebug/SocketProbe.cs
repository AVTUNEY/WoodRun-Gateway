using System.Net.Sockets;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Host.Tests.RequestDebug;

internal sealed class SocketProbe(HttpMessageInvoker independentClient, Uri tlsAddress, int port)
{
    public async Task RunAsync(PluginServices services, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, tlsAddress);
        using var response = await independentClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var udp = new UdpClient();
        using var peer = services.ObserveSocketPeer("127.0.0.1", port, datagram: true);
        udp.Connect("127.0.0.1", port);
    }
}
