namespace WoodRun.Plugins.Observability.Zipkin;

internal static class ZipkinTags
{
    public const string Error = "error";
    public const string LocalComponent = "lc";
    public const string LocalComponentValue = "woodrun";
    public const string HttpMethod = "http.method";
    public const string HttpHost = "http.host";
    public const string HttpPath = "http.path";
    public const string HttpProtocol = "http.protocol";
    public const string HttpStatusCode = "http.status_code";
    public const string PeerHostname = "peer.hostname";
    public const string Service = "woodrun.service";
    public const string ServiceName = "woodrun.service_name";
    public const string Route = "woodrun.route";
    public const string RouteName = "woodrun.route_name";
    public const string BalancerTry = "woodrun.balancer.try";
    public const string BalancerState = "woodrun.balancer.state";
    public const string Consumer = "woodrun.consumer";
    public const string Credential = "woodrun.credential";
    public const string NodeId = "woodrun.node.id";
    public const string RewriteDuration = "woodrun.rewrite.duration_ms";
    public const string AccessDuration = "woodrun.access.duration_ms";
    public const string HeaderFilterDuration = "woodrun.header_filter.duration_ms";
    public const string BodyFilterDuration = "woodrun.body_filter.duration_ms";
    public const string PrereadDuration = "woodrun.preread.duration_ms";

    public static IReadOnlyList<string> Protected { get; } =
    [
        Error, HttpMethod, HttpPath, HttpStatusCode, BalancerState, BalancerTry, Consumer,
        Credential, NodeId, Route, Service, LocalComponent, PeerHostname,
    ];
}
