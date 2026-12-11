using System.Diagnostics;
using System.IO.Pipelines;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Connections;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Streams;
using WoodRun.Proxy.Snapshots;
using WoodRun.Proxy.Streams.Tls;
using WoodRun.Router.Snapshot;

namespace WoodRun.Proxy.Streams;

public sealed class StreamProxy(ProxySnapshotProvider snapshots, ProxyOptions options, ILogger logger, Func<string?, X509Certificate2>? certificates = null, TimeProvider? time = null)
{
    private const int NoRouteStatus = 500;
    private const int NoServiceStatus = 503;

    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public Task HandleAsync(ConnectionContext connection) => RunAsync(connection, secure: false);

    public Task HandleTlsAsync(ConnectionContext connection) => RunAsync(connection, secure: true);

    private async Task RunAsync(ConnectionContext connection, bool secure)
    {
        ArgumentNullException.ThrowIfNull(connection);
        var started = Stopwatch.GetTimestamp();
        var snapshot = snapshots.Current;
        var local = connection.LocalEndPoint as IPEndPoint;
        var serverPort = local is null ? 0 : options.HostPorts.GetValueOrDefault(local.Port, local.Port);
        var context = new StreamContext(snapshot.Config, connection.RemoteEndPoint as IPEndPoint, serverPort, StreamRouterSnapshot.TcpScheme);
        context.Log.StartedAtMilliseconds = _time.GetUtcNow().ToUnixTimeMilliseconds();
        var session = new StreamSession(snapshot, context, _time, logger) { LocalAddress = local?.Address };
        var accepted = StreamTlsAcceptance.Plain(connection.Transport);
        try
        {
            accepted = secure ? await new StreamTlsAcceptor(session, certificates, logger).AcceptAsync(connection) : accepted;
            if (accepted.Client is { } client)
            {
                await ProxyAsync(session, client, connection.ConnectionClosed);
            }
        }
        finally
        {
            await accepted.CloseAsync();
            await connection.Transport.Output.CompleteAsync();
            await connection.Transport.Input.CompleteAsync();
            if (accepted.Logged)
            {
                StreamLogs.Fill(session, started);
                StreamPluginRun.Log(session, snapshot.StreamPlugins.Globals);
            }
        }
    }

    private async Task ProxyAsync(StreamSession session, IDuplexPipe client, CancellationToken cancellationToken)
    {
        var context = session.Context;
        if (session.Match is null)
        {
            var request = StreamRouterSnapshot.Request(StreamRouterSnapshot.TcpScheme, context.Client, session.LocalAddress, context.ServerPort, null);
            if (session.Snapshot.StreamRouter.Execute(request) is not { } found)
            {
                StreamProxyLog.NoRoute(logger);
                context.Exit(NoRouteStatus);
                return;
            }

            session.Matched(found);
        }

        await StreamPluginRun.PrereadAsync(session, session.Snapshot.StreamPlugins.For(session.Match!.Route));
        if (context.Exited)
        {
            return;
        }

        if (session.Match.Service is null)
        {
            StreamProxyLog.NoService(logger);
            context.Exit(NoServiceStatus);
            return;
        }

        await ConnectAndRelayAsync(session, client, cancellationToken);
    }

    private async Task ConnectAndRelayAsync(StreamSession session, IDuplexPipe client, CancellationToken cancellationToken)
    {
        var connector = new StreamConnector(session, snapshots.Resolver);
        await using var upstream = await connector.ConnectAsync(cancellationToken);
        if (upstream is null)
        {
            return;
        }

        session.ConnectedAt = Stopwatch.GetTimestamp();
        await new StreamRelay(client, upstream.Stream!, connector.IdleTimeout, session.Counters).RunAsync(cancellationToken);
    }
}
