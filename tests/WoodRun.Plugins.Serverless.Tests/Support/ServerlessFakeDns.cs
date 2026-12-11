using System.Net;
using System.Net.Sockets;

namespace WoodRun.Plugins.Serverless.Tests.Support;

internal sealed class ServerlessFakeDns
{
    private readonly Dictionary<string, IPAddress> _names = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, int> _ports = [];

    public ServerlessFakeDns Map(string name, IPAddress address)
    {
        _names[name] = address;
        return this;
    }

    public ServerlessFakeDns RewritePort(int from, int to)
    {
        _ports[from] = to;
        return this;
    }

    public ServerlessNetwork Network() => new() { Connect = ConnectAsync };

    private async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var endpoint = context.DnsEndPoint;
        var address = _names.GetValueOrDefault(endpoint.Host) ?? (IPAddress.TryParse(endpoint.Host, out var literal) ? literal : null);
        if (address is null)
        {
            throw new SocketException((int)SocketError.HostNotFound, endpoint.Host + " could not be resolved (3: Host not found)");
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(address, _ports.GetValueOrDefault(endpoint.Port, endpoint.Port), cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
