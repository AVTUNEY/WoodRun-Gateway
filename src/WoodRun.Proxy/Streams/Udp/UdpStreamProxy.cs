using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Streams;
using WoodRun.Proxy.Snapshots;
using WoodRun.Router.Snapshot;

namespace WoodRun.Proxy.Streams.Udp;

public sealed class UdpStreamProxy(ProxySnapshotProvider snapshots, ProxyOptions options, ILogger logger, TimeProvider? time = null)
{
    private const int MaxDatagram = 65535;
    private const int NoRouteStatus = 500;
    private const int NoServiceStatus = 503;

    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly ConcurrentDictionary<IPEndPoint, UdpSession> _sessions = new();

    public async Task RunAsync(Socket listener, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(listener);
        var buffer = new byte[MaxDatagram];
        EndPoint any = new IPEndPoint(listener.AddressFamily == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, 0);
        while (!cancellationToken.IsCancellationRequested)
        {
            var received = await listener.ReceiveFromAsync(buffer, SocketFlags.None, any, cancellationToken);
            var client = (IPEndPoint)received.RemoteEndPoint;
            var datagram = buffer.AsSpan(0, received.ReceivedBytes).ToArray();
            if (_sessions.TryGetValue(client, out var existing) && existing.TryEnqueue(datagram))
            {
                continue;
            }

            var session = Start(listener, client, cancellationToken);
            session.TryEnqueue(datagram);
        }
    }

    private UdpSession Start(Socket listener, IPEndPoint client, CancellationToken cancellationToken)
    {
        var snapshot = snapshots.Current;
        var local = listener.LocalEndPoint as IPEndPoint;
        var serverPort = local is null ? 0 : options.HostPorts.GetValueOrDefault(local.Port, local.Port);
        var context = new StreamContext(snapshot.Config, client, serverPort, StreamRouterSnapshot.UdpScheme);
        context.Log.StartedAtMilliseconds = _time.GetUtcNow().ToUnixTimeMilliseconds();
        var session = new UdpSession(new StreamSession(snapshot, context, _time, logger) { LocalAddress = local?.Address }, listener, client);
        _sessions[client] = session;
        _ = RunSessionAsync(session, client, cancellationToken);
        return session;
    }

    private async Task RunSessionAsync(UdpSession udp, IPEndPoint client, CancellationToken cancellationToken)
    {
        var session = udp.Session;
        try
        {
            await ProxyAsync(udp, cancellationToken);
        }
        finally
        {
            _sessions.TryRemove(new KeyValuePair<IPEndPoint, UdpSession>(client, udp));
            udp.Complete();
            StreamLogs.Fill(session, udp.Started);
            StreamPluginRun.Log(session, session.Snapshot.StreamPlugins.Globals);
        }
    }

    private async Task ProxyAsync(UdpSession udp, CancellationToken cancellationToken)
    {
        var session = udp.Session;
        var context = session.Context;
        var request = StreamRouterSnapshot.Request(StreamRouterSnapshot.UdpScheme, context.Client, session.LocalAddress, context.ServerPort, null);
        if (session.Snapshot.StreamRouter.Execute(request) is not { } match)
        {
            StreamProxyLog.NoRoute(logger);
            context.Exit(NoRouteStatus);
            return;
        }

        session.Matched(match);
        await StreamPluginRun.PrereadAsync(session, session.Snapshot.StreamPlugins.For(match.Route));
        if (context.Exited || match.Service is null)
        {
            if (!context.Exited)
            {
                StreamProxyLog.NoService(logger);
                context.Exit(NoServiceStatus);
            }

            return;
        }

        var connector = new StreamConnector(session, snapshots.Resolver);
        await using var upstream = await connector.ConnectAsync(cancellationToken);
        if (upstream?.Datagram is { } socket)
        {
            session.ConnectedAt = Stopwatch.GetTimestamp();
            await udp.RelayAsync(socket, connector.IdleTimeout, cancellationToken);
        }
    }
}
