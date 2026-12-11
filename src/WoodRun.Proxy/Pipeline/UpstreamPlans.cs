using System.Globalization;
using System.Net;
using WoodRun.Core.Entities;
using WoodRun.Proxy.Connections;
using WoodRun.Router.Snapshot;

namespace WoodRun.Proxy.Pipeline;

internal static class UpstreamPlans
{
    private const int DefaultTimeoutMilliseconds = 60000;
    private const string HttpsScheme = "https";

    public static UpstreamPlan Build(RouteMatch match, Service service, IPEndPoint endpoint, string hostname, PoolHostNames poolNames, Tls.ServiceTlsProfile profile, string? hostOverride = null, string? schemeOverride = null)
    {
        var scheme = schemeOverride ?? match.UpstreamScheme ?? "http";
        var hostHeader = hostOverride is { Length: > 0 } changed ? changed
            : match.UpstreamHost is { Length: > 0 } preserved ? preserved
            : HostHeader(hostname, endpoint.Port, scheme);
        var usesTls = schemeOverride is null ? service.Protocol is Protocol.Https or Protocol.Grpcs : schemeOverride == HttpsScheme;
        var tls = usesTls
            ? new UpstreamTls(UpstreamHostHeader.ServerNameFor(hostHeader), UpstreamHostHeader.WithoutPort(hostHeader), service.TlsVerify ?? false, service.Protocol == Protocol.Grpcs)
            {
                ClientCertificate = profile.ClientCertificate,
                Authorities = profile.Authorities,
                VerifyDepth = profile.VerifyDepth,
                Identity = profile.Identity,
            }
            : null;
        var plan = new UpstreamPlan(
            endpoint,
            hostHeader,
            tls,
            service.Protocol != Protocol.Grpcs,
            TimeSpan.FromMilliseconds(service.ConnectTimeout ?? DefaultTimeoutMilliseconds),
            TimeSpan.FromMilliseconds(service.WriteTimeout ?? DefaultTimeoutMilliseconds),
            TimeSpan.FromMilliseconds(service.ReadTimeout ?? DefaultTimeoutMilliseconds),
            "",
            service.Protocol is Protocol.Grpc or Protocol.Grpcs);
        var destinationScheme = service.Protocol == Protocol.Grpcs ? "https" : "http";
        return plan with { DestinationPrefix = string.Create(CultureInfo.InvariantCulture, $"{destinationScheme}://{poolNames.For(plan)}:{endpoint.Port}") };
    }

    public static string HostHeader(string hostname, int port, string scheme)
    {
        var defaultPort = (port == 80 && scheme is "http" or "grpc") || (port == 443 && scheme is "https" or "grpcs");
        return defaultPort ? hostname : string.Create(CultureInfo.InvariantCulture, $"{hostname}:{port}");
    }
}
