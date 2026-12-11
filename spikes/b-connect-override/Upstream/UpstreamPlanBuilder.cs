using System.Globalization;
using System.Net;

namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal static class UpstreamPlanBuilder
{
    public static UpstreamPlan Build(ServiceDefinition service, IPEndPoint target, string clientHost, UpstreamUriMode mode)
    {
        var hostHeader = service.PreserveHost ? clientHost : UpstreamHostHeader.For(service);
        var plan = new UpstreamPlan(
            target,
            hostHeader,
            CreateTls(service, hostHeader),
            mode is not (UpstreamUriMode.HandlerTls or UpstreamUriMode.HandlerTlsPoolKeyHost),
            TimeSpan.FromMilliseconds(service.ConnectTimeoutMs),
            TimeSpan.FromMilliseconds(service.WriteTimeoutMs),
            TimeSpan.FromMilliseconds(service.ReadTimeoutMs),
            string.Empty);
        return plan with { DestinationPrefix = DestinationPrefixFor(plan, service, mode) };
    }

    private static UpstreamTls? CreateTls(ServiceDefinition service, string hostHeader) =>
        ServiceProtocols.IsTls(service.Protocol)
            ? new UpstreamTls(
                UpstreamHostHeader.ServerNameFor(hostHeader),
                UpstreamHostHeader.WithoutPort(hostHeader),
                service.TlsVerify,
                ServiceProtocols.IsHttp2(service.Protocol))
            : null;

    private static string DestinationPrefixFor(UpstreamPlan plan, ServiceDefinition service, UpstreamUriMode mode) => mode switch
    {
        UpstreamUriMode.PoolKeyHost => Invariant($"http://{PoolHostName.For(plan)}:{plan.Endpoint.Port}"),
        UpstreamUriMode.NaiveServiceHost => Invariant($"http://{service.Host}:{service.Port}"),
        UpstreamUriMode.NaiveEndpointOnly => Invariant($"http://{plan.Endpoint}"),
        UpstreamUriMode.HandlerTls => Invariant($"https://{plan.Endpoint}"),
        UpstreamUriMode.HandlerTlsPoolKeyHost => Invariant($"https://{PoolHostName.For(plan)}:{plan.Endpoint.Port}"),
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    };

    private static string Invariant(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);
}
