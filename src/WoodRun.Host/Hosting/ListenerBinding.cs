using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using WoodRun.Admin;
using WoodRun.Admin.Node;
using WoodRun.Configuration;

namespace WoodRun.Host.Hosting;

internal static class ListenerBinding
{
    private const string Localhost = "localhost";

    public static bool CanBind(Listener listener) => IsLocalhost(listener) || IPAddress.TryParse(Host(listener), out _);

    public static void Bind(KestrelServerOptions options, Listener listener, GatewayNode node, Func<string?, X509Certificate2> certificates)
    {
        if (IsLocalhost(listener))
        {
            options.ListenLocalhost(listener.Port, listen => Configure(listen, listener, node, certificates));
            return;
        }

        options.Listen(IPAddress.Parse(Host(listener)), listener.Port, listen => Configure(listen, listener, node, certificates));
    }

    public static void BindCluster(KestrelServerOptions options, Listener listener, Action<HttpsConnectionAdapterOptions> secure)
    {
        Action<ListenOptions> configure = listen =>
        {
            listen.Protocols = HttpProtocols.Http1;
            var https = new HttpsConnectionAdapterOptions();
            secure(https);
            listen.UseHttps(https);
        };
        if (IsLocalhost(listener))
        {
            options.ListenLocalhost(listener.Port, configure);
            return;
        }

        options.Listen(IPAddress.Parse(Host(listener)), listener.Port, configure);
    }

    private static void Configure(ListenOptions listen, Listener listener, GatewayNode node, Func<string?, X509Certificate2> certificates)
    {
        listen.TrackWoodRunConnections(node);
        if (!listener.Ssl)
        {
            listen.Protocols = listener.Http2 ? HttpProtocols.Http2 : HttpProtocols.Http1;
            return;
        }

        listen.Protocols = listener.Http2 ? HttpProtocols.Http1AndHttp2 : HttpProtocols.Http1;
        listen.UseHttps(new HttpsConnectionAdapterOptions
        {
            ServerCertificateSelector = (_, serverName) => certificates(serverName),
        });
    }

    private static string Host(Listener listener) => listener.Ip.Trim('[', ']');

    private static bool IsLocalhost(Listener listener) =>
        string.Equals(Host(listener), Localhost, StringComparison.OrdinalIgnoreCase);
}
