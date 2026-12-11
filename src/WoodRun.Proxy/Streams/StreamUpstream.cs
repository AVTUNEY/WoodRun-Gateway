using System.Net.Sockets;
using WoodRun.Balancer;

namespace WoodRun.Proxy.Streams;

internal sealed record StreamUpstream(Stream? Stream, Socket? Datagram, UpstreamBalancer? Balancer, PeerHandle Handle) : IAsyncDisposable
{
    public async ValueTask DisposeAsync()
    {
        Balancer?.Release(Handle);
        Datagram?.Dispose();
        if (Stream is not null)
        {
            await Stream.DisposeAsync();
        }
    }
}
