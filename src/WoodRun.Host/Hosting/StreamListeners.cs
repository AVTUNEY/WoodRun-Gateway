using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WoodRun.Configuration;
using WoodRun.Proxy;
using WoodRun.Proxy.Snapshots;
using WoodRun.Proxy.Streams;
using WoodRun.Proxy.Streams.Udp;

namespace WoodRun.Host.Hosting;

internal static class StreamListeners
{
    public const string LogCategory = "woodrun.stream";

    private const string TcpScheme = "tcp";
    private const string TlsScheme = "tls";

    public static async Task<(IReadOnlyList<Uri> Addresses, UdpListeners? Udp)> StartAsync(List<WebApplication> applications, WoodRunConfiguration configuration, StreamProxyParts parts, CancellationToken cancellationToken)
    {
        var bindable = configuration.Listeners.Stream.Where(ListenerBinding.CanBind).ToList();
        var tcp = bindable.Where(static listener => !listener.Udp).ToList();
        var udp = bindable.Where(static listener => listener.Udp).ToList();
        if (bindable.Count == 0)
        {
            return ([], null);
        }

        IReadOnlyList<Uri> tcpAddresses = [];
        if (tcp.Count > 0)
        {
            tcpAddresses = await StartTcpAsync(applications, tcp, parts, cancellationToken);
        }

        var udpListeners = udp.Count == 0 ? null : UdpListeners.Start(udp, parts);
        return ([.. tcpAddresses, .. udpListeners?.Addresses ?? []], udpListeners);
    }

    private static async Task<IReadOnlyList<Uri>> StartTcpAsync(List<WebApplication> applications, List<Listener> tcp, StreamProxyParts parts, CancellationToken cancellationToken)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.AddSimpleConsole();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        StreamProxy? proxy = null;
        var bound = new List<(ListenOptions Options, bool Ssl)>();
        builder.WebHost.ConfigureKestrel(kestrel => tcp.ForEach(listener => Bind(kestrel, listener, bound, connection => listener.Ssl ? proxy!.HandleTlsAsync(connection) : proxy!.HandleAsync(connection))));
        var application = builder.Build();
        var logger = application.Services.GetRequiredService<ILoggerFactory>().CreateLogger(LogCategory);
        proxy = new StreamProxy(parts.Snapshots, parts.Options, logger, parts.Certificates);
        await application.StartAsync(cancellationToken);
        applications.Add(application);
        return [.. bound.Where(static entry => entry.Options.IPEndPoint is not null).Select(static entry => new UriBuilder(entry.Ssl ? TlsScheme : TcpScheme, entry.Options.IPEndPoint!.Address.ToString(), entry.Options.IPEndPoint.Port).Uri)];
    }

    private static void Bind(KestrelServerOptions kestrel, Listener listener, List<(ListenOptions Options, bool Ssl)> bound, Func<ConnectionContext, Task> handle)
    {
        var host = listener.Ip.Trim('[', ']');
        Action<ListenOptions> configure = listen =>
        {
            bound.Add((listen, listener.Ssl));
            listen.Run(connection => handle(connection));
        };
        if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            kestrel.ListenLocalhost(listener.Port, configure);
            return;
        }

        kestrel.Listen(IPAddress.Parse(host), listener.Port, configure);
    }
}
