using System.Net;
using WoodRun.Cli;
using WoodRun.Configuration;
using WoodRun.Core;
using WoodRun.Proxy;

namespace WoodRun.Host.Hosting;

internal static class ProxyOptionsFactory
{
    private const string DefaultErrorType = "text/plain";

    public static ProxyOptions Create(WoodRunConfiguration configuration, ILogger logger) => new()
    {
        Tracing = Pdk.Tracing.Instrumentation.TraceOptions.Create(configuration.Runtime.TracingInstrumentations, configuration.Runtime.TracingSamplingRate ?? 0.01, configuration.LoadedPlugins),
        RequestDebug = RequestDebugTokenFile.Initialize(configuration, logger),
        ServerToken = "woodrun/" + ProductVersion.Current,
        RouterFlavor = DeclarativeLoaders.Flavor(configuration.Runtime.RouterFlavor),
        EnabledHeaders = configuration.Proxy.EnabledHeaders.Downstream,
        EnabledUpstreamHeaders = configuration.Proxy.EnabledHeaders.Upstream,
        TrustedIps = [.. configuration.Proxy.TrustedIps.Select(Network).OfType<IPNetwork>()],
        ErrorDefaultType = configuration.Proxy.ErrorDefaultType ?? DefaultErrorType,
        HostPorts = configuration.Proxy.HostPorts,
        RealIpHeader = configuration.Proxy.RealIpHeader,
        RealIpRecursive = configuration.Proxy.RealIpRecursive == "on",
        Charset = configuration.Values.TryGetValue("nginx_http_charset", out var charset) && charset.ToDisplayString() is { Length: > 0 } value && value != "off" ? value : null,
    };

    private static IPNetwork? Network(string entry) =>
        Core.Tools.IpRange.TryParse(entry, out var range) ? range.Network : null;
}
