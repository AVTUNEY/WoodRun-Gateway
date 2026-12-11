using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

namespace WoodRun.Proxy.Streams.Udp;

internal sealed class UdpSession(StreamSession session, Socket listener, IPEndPoint client)
{
    private const int MaxDatagram = 65535;

    private readonly Channel<byte[]> _datagrams = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });

    public StreamSession Session { get; } = session;

    public bool TryEnqueue(byte[] datagram) => _datagrams.Writer.TryWrite(datagram);

    public void Complete() => _datagrams.Writer.TryComplete();

    public async Task RelayAsync(Socket upstream, TimeSpan idleTimeout, CancellationToken cancellationToken)
    {
        using var idle = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        idle.CancelAfter(idleTimeout);
        var toUpstream = ClientToUpstreamAsync(upstream, idle, idleTimeout);
        var toClient = UpstreamToClientAsync(upstream, idle, idleTimeout);
        await Task.WhenAny(toUpstream, toClient);
        await idle.CancelAsync();
        await Task.WhenAll(Quietly(toUpstream), Quietly(toClient));
    }

    public async Task DrainAsync(CancellationToken cancellationToken)
    {
        await foreach (var datagram in _datagrams.Reader.ReadAllAsync(cancellationToken))
        {
            Session.Counters.ClientReceived += datagram.Length;
        }
    }

    private async Task ClientToUpstreamAsync(Socket upstream, CancellationTokenSource idle, TimeSpan idleTimeout)
    {
        await foreach (var datagram in _datagrams.Reader.ReadAllAsync(idle.Token))
        {
            Session.Counters.ClientReceived += datagram.Length;
            await upstream.SendAsync(datagram, SocketFlags.None, idle.Token);
            Session.Counters.UpstreamSent += datagram.Length;
            idle.CancelAfter(idleTimeout);
        }
    }

    private async Task UpstreamToClientAsync(Socket upstream, CancellationTokenSource idle, TimeSpan idleTimeout)
    {
        var buffer = new byte[MaxDatagram];
        while (true)
        {
            var read = await upstream.ReceiveAsync(buffer, SocketFlags.None, idle.Token);
            Session.Counters.UpstreamReceived += read;
            await listener.SendToAsync(buffer.AsMemory(0, read), SocketFlags.None, client, idle.Token);
            Session.Counters.ClientSent += read;
            idle.CancelAfter(idleTimeout);
        }
    }

    private static async Task Quietly(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception exception) when (exception is OperationCanceledException or SocketException or ObjectDisposedException or ChannelClosedException)
        {
            return;
        }
    }

    public long Started { get; } = Stopwatch.GetTimestamp();
}
