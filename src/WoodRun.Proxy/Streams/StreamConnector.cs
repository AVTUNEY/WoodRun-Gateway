using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using WoodRun.Balancer;
using WoodRun.Core.Entities;
using WoodRun.Core.Tools;
using WoodRun.Proxy.Pipeline;

namespace WoodRun.Proxy.Streams;

internal sealed class StreamConnector(StreamSession session, UpstreamResolver resolver)
{
    private const int DefaultRetries = 5;
    private const int DefaultTimeoutMilliseconds = 60000;
    private const int BadGateway = 502;
    private const int NoStatus = 0;
    private const int ServiceUnavailable = 503;
    private const string NoPeer = "failure to get a peer from the ring-balancer";

    private readonly Service _service = session.Context.Service!;
    private UpstreamBalancer? _balancer;
    private PeerHandle _handle = PeerHandle.None;
    private string _hashValue = "";

    public async ValueTask<StreamUpstream?> ConnectAsync(CancellationToken cancellationToken)
    {
        await PrepareAsync(cancellationToken);
        var retries = _service.Retries ?? DefaultRetries;
        for (var attempt = 0; attempt <= retries; attempt++)
        {
            var selectedAt = Stopwatch.GetTimestamp();
            var target = await SelectAsync(cancellationToken);
            session.Tries.Start(target, selectedAt);
            if (target.Endpoint is not { } endpoint)
            {
                StreamProxyLog.NoPeer(session.Logger, target.Error!);
                session.Context.Exit(target.ErrorStatus);
                return null;
            }

            session.Counters.UpstreamAttempts++;
            if (_service.Protocol == Protocol.Udp)
            {
                session.Counters.UpstreamConnected = true;
                return new StreamUpstream(null, await OpenDatagramAsync(endpoint, cancellationToken), _balancer, _handle);
            }

            if (await OpenAsync(endpoint, target.Hostname, cancellationToken) is { } stream)
            {
                session.Counters.UpstreamConnected = true;
                return new StreamUpstream(stream, null, _balancer, _handle);
            }

            if (attempt < retries)
            {
                session.Tries.Fail(NoStatus, retried: false);
            }

            _balancer?.ReportTcpFailure(_handle);
        }

        _balancer?.Release(_handle);
        session.Context.Exit(BadGateway);
        return null;
    }

    public TimeSpan IdleTimeout => TimeSpan.FromMilliseconds(Math.Max(_service.ReadTimeout ?? DefaultTimeoutMilliseconds, _service.WriteTimeout ?? DefaultTimeoutMilliseconds));

    private async ValueTask PrepareAsync(CancellationToken cancellationToken)
    {
        if (session.Match!.UpstreamUrl.Type != HostnameType.Name || session.Snapshot.Balancers.Find(_service.Host) is not { } balancer)
        {
            return;
        }

        _balancer = balancer;
        _handle = new PeerHandle();
        await balancer.EnsureResolvedAsync(resolver, cancellationToken);
        _hashValue = StreamHashValues.Compute(session.Context, balancer.Upstream);
    }

    private async ValueTask<UpstreamTarget> SelectAsync(CancellationToken cancellationToken)
    {
        if (_balancer is null)
        {
            var (address, port, error) = await resolver.ResolveAsync(_service.Host, _service.Port, cancellationToken);
            return address is not null
                ? UpstreamTarget.Found(new IPEndPoint(address, port), _service.Host)
                : UpstreamTarget.Failed(ServiceUnavailable, error ?? "name resolution failed");
        }

        if (_balancer.GetPeer(_handle, _hashValue).Peer is not { } peer)
        {
            return UpstreamTarget.Failed(ServiceUnavailable, NoPeer);
        }

        return UpstreamTarget.Found(new IPEndPoint(peer.Ip, peer.Port), _balancer.Upstream.HostHeader ?? peer.HostHeader ?? peer.Address.IpText);
    }

    private static async ValueTask<Socket> OpenDatagramAsync(IPEndPoint endpoint, CancellationToken cancellationToken)
    {
        var socket = new Socket(endpoint.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
        await socket.ConnectAsync(endpoint, cancellationToken);
        return socket;
    }

    private async ValueTask<System.IO.Stream?> OpenAsync(IPEndPoint endpoint, string hostname, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromMilliseconds(_service.ConnectTimeout ?? DefaultTimeoutMilliseconds));
        var socket = new Socket(endpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(endpoint, deadline.Token);
            System.IO.Stream stream = new NetworkStream(socket, ownsSocket: true);
            return _service.Protocol == Protocol.Tls ? await AuthenticateAsync(stream, hostname, deadline.Token) : stream;
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException or IOException or System.Security.Authentication.AuthenticationException && !cancellationToken.IsCancellationRequested)
        {
            StreamProxyLog.ConnectFailed(session.Logger, endpoint.ToString(), exception);
            socket.Dispose();
            return null;
        }
    }

    private async ValueTask<System.IO.Stream> AuthenticateAsync(System.IO.Stream transport, string hostname, CancellationToken cancellationToken)
    {
        var serverName = session.Match!.UpstreamHost ?? hostname;
        var verify = _service.TlsVerify ?? false;
        var tls = new SslStream(transport, leaveInnerStreamOpen: false, (_, _, _, errors) => !verify || errors == SslPolicyErrors.None);
        await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = serverName }, cancellationToken);
        return tls;
    }
}
