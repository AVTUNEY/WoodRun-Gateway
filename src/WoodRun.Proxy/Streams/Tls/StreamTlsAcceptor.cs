using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Connections;
using Microsoft.Extensions.Logging;
using WoodRun.Core.Entities;
using WoodRun.Router.Snapshot;

namespace WoodRun.Proxy.Streams.Tls;

internal sealed class StreamTlsAcceptor(StreamSession session, Func<string?, X509Certificate2>? certificates, ILogger logger)
{
    public async ValueTask<StreamTlsAcceptance> AcceptAsync(ConnectionContext connection)
    {
        var context = session.Context;
        var sni = await ClientHelloReader.PeekServerNameAsync(connection.Transport.Input, connection.ConnectionClosed);
        var request = StreamRouterSnapshot.Request(StreamRouterSnapshot.SchemeFor(udp: false, sni), context.Client, session.LocalAddress, context.ServerPort, sni);
        if (session.Snapshot.StreamRouter.Execute(request) is not { } match)
        {
            StreamProxyLog.NoRoute(logger);
            return StreamTlsAcceptance.Ended;
        }

        context.Protocol = StreamRouterSnapshot.TlsScheme;
        context.Sni = sni;
        session.SecondLayer();
        if (match.Route.Protocols.Contains(Protocol.TlsPassthrough) && !match.Route.Protocols.Contains(Protocol.Tls))
        {
            session.Matched(match);
            return StreamTlsAcceptance.Plain(connection.Transport);
        }

        if (!match.Route.Protocols.Contains(Protocol.Tls) || certificates is null)
        {
            StreamProxyLog.UnexpectedProtocols(logger);
            return StreamTlsAcceptance.Ended;
        }

        return await TerminateAsync(connection, match);
    }

    private async ValueTask<StreamTlsAcceptance> TerminateAsync(ConnectionContext connection, RouteMatch match)
    {
        var transport = new DuplexStream(connection.Transport.Input.AsStream(leaveOpen: true), connection.Transport.Output.AsStream(leaveOpen: true));
        var tls = new SslStream(transport, leaveInnerStreamOpen: false);
        try
        {
            var options = new SslServerAuthenticationOptions { ServerCertificateSelectionCallback = (_, serverName) => certificates!(serverName) };
            await tls.AuthenticateAsServerAsync(options, connection.ConnectionClosed);
        }
        catch (Exception exception) when (exception is AuthenticationException or IOException or OperationCanceledException)
        {
            StreamProxyLog.HandshakeFailed(logger, exception);
            await tls.DisposeAsync();
            return StreamTlsAcceptance.Ended;
        }

        session.Matched(match);
        session.Context.Sni = string.IsNullOrEmpty(tls.TargetHostName) ? session.Context.Sni : tls.TargetHostName;
        session.TlsVersion(tls.SslProtocol, WoodRun.Pdk.Logging.OpenSslCipherNames.From(tls.NegotiatedCipherSuite.ToString()));
        var pipe = new StreamPipe(tls);
        return new StreamTlsAcceptance(pipe, Logged: true, tls, pipe);
    }
}
