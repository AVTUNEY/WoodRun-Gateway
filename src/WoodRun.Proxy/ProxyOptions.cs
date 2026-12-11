using System.Net;
using WoodRun.Core;

namespace WoodRun.Proxy;

public sealed record ProxyOptions
{
    public required string ServerToken { get; init; }

    public Pdk.Tracing.Instrumentation.TraceOptions? Tracing { get; init; }

    public Timing.RequestDebugAccess? RequestDebug { get; init; }

    public RouterFlavor RouterFlavor { get; init; } = RouterFlavor.TraditionalCompatible;

    public IReadOnlySet<string> EnabledHeaders { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    public IReadOnlySet<string> EnabledUpstreamHeaders { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    public IReadOnlyList<IPNetwork> TrustedIps { get; init; } = [];

    public string ErrorDefaultType { get; init; } = "text/plain";

    public string? RealIpHeader { get; init; } = "X-Real-IP";

    public bool RealIpRecursive { get; init; }

    public IReadOnlyDictionary<int, int> HostPorts { get; init; } = new Dictionary<int, int>();

    public string? Charset { get; init; } = "UTF-8";

    public string ViaHttp11 => field ??= "1.1 " + ServerToken;

    public string ViaHttp10 => field ??= "1 " + ServerToken;

    public string ViaHttp2 => field ??= "2 " + ServerToken;

    public string ViaHttp3 => field ??= "3 " + ServerToken;

    public bool IsEnabled(string header) => EnabledHeaders.Contains(header);

    public bool IsEnabledUpstream(string header) => EnabledUpstreamHeaders.Contains(header);

    public bool IsTrusted(IPAddress? address) =>
        address is not null && TrustedIps.Any(network => network.BaseAddress.AddressFamily == address.AddressFamily && network.Contains(address));
}
