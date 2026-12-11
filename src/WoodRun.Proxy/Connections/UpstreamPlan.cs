using System.Net;

namespace WoodRun.Proxy.Connections;

internal sealed record UpstreamPlan(
    IPEndPoint Endpoint,
    string HostHeader,
    UpstreamTls? Tls,
    bool TlsInConnectCallback,
    TimeSpan ConnectTimeout,
    TimeSpan WriteTimeout,
    TimeSpan ReadTimeout,
    string DestinationPrefix,
    bool Http2 = false)
{
    public static readonly HttpRequestOptionsKey<UpstreamPlan> OptionKey = new("woodrun.upstream-plan");

    public static UpstreamPlan From(HttpRequestMessage request) =>
        request.Options.TryGetValue(OptionKey, out var plan)
            ? plan
            : throw new InvalidOperationException("request has no upstream plan");

    public Version HttpVersion => Http2 || Tls is { Http2: true } ? System.Net.HttpVersion.Version20 : System.Net.HttpVersion.Version11;
}
