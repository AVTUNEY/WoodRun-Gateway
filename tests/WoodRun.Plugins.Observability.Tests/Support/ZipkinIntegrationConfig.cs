namespace WoodRun.Plugins.Observability.Tests.Support;

internal static class ZipkinIntegrationConfig
{
    public const string RouteHost = "http-route";
    public const string IgnoreHost = "http-route-ignore";
    public const string W3cHost = "http-route-w3c";
    public const string DatadogHost = "http-route-dd";
    public const string InstanaHost = "http-route-ins";
    public const string ClearHost = "http-clear-route";
    public const string NoPreserveHost = "http-no-preserve-route";
    public const string GrpcHost = "grpc-route";
    public const string GrpcService = "grpc-service";
    public const string TcpService = "tcp-service";

    private const string AllExtractors = """["b3","w3c","jaeger","ot","datadog","aws","gcp","instana"]""";
    private const string ReorderedExtractors = """["b3","w3c","jaeger","ot","aws","datadog","gcp","instana"]""";

    public static string DurationTags(string endpoint, ZipkinIntegrationPorts ports) =>
        ZipkinConfigs.Document(
            Services([ZipkinConfigs.Route("http-route-main", RouteHost, "\"preserve_host\":true,")], ports),
            [ZipkinConfigs.Plugin($$"""{"sample_ratio":1,"http_endpoint":"{{endpoint}}","static_tags":[{"name":"static","value":"ok"}],"default_header_type":"b3-single","phase_duration_flavor":"tags"}""", ZipkinConfigs.AllProtocols)]);

    public static string Build(bool newPropagation, int byteCount, string endpoint, ZipkinIntegrationPorts ports)
    {
        var routes = new List<string> { ZipkinConfigs.Route("http-route-main", RouteHost, "\"preserve_host\":true,") };
        routes.AddRange(newPropagation ? NewRoutes(endpoint) : OldRoutes(endpoint));
        var global = newPropagation
            ? $$$"""{"sample_ratio":1,"http_endpoint":"{{{endpoint}}}","traceid_byte_count":{{{byteCount}}},"static_tags":[{"name":"static","value":"ok"}],"propagation":{"extract":{{{AllExtractors}}},"inject":["preserve"],"default_format":"b3-single"}}"""
            : $$"""{"sample_ratio":1,"http_endpoint":"{{endpoint}}","traceid_byte_count":{{byteCount}},"static_tags":[{"name":"static","value":"ok"}],"default_header_type":"b3-single"}""";
        return ZipkinConfigs.Document(Services(routes, ports), [ZipkinConfigs.Plugin(global, ZipkinConfigs.AllProtocols)]);
    }

    private static IEnumerable<string> Services(IEnumerable<string> routes, ZipkinIntegrationPorts ports) =>
    [
        ZipkinConfigs.Service(ZipkinConfigs.HttpService, ZipkinConfigs.HttpUrl(ports.Http), [.. routes]),
        ZipkinConfigs.Service(GrpcService, $"grpc://127.0.0.1:{ports.Grpc}", $$"""{"name":"grpc-route-main","protocols":["grpc"],"hosts":["{{GrpcHost}}"]}"""),
        ZipkinConfigs.Service(TcpService, $"tcp://127.0.0.1:{ports.Stream}", """{"name":"tcp-route-main","protocols":["tcp"],"sources":[{"ip":"127.0.0.1"}]}"""),
    ];

    private static IEnumerable<string> OldRoutes(string endpoint) =>
    [
        RoutePlugin(IgnoreHost, endpoint, "\"header_type\":\"ignore\",\"default_header_type\":\"w3c\""),
        RoutePlugin(W3cHost, endpoint, "\"header_type\":\"w3c\",\"default_header_type\":\"b3-single\""),
        RoutePlugin(DatadogHost, endpoint, "\"header_type\":\"datadog\",\"default_header_type\":\"datadog\""),
        RoutePlugin(InstanaHost, endpoint, "\"header_type\":\"instana\",\"default_header_type\":\"instana\""),
    ];

    private static IEnumerable<string> NewRoutes(string endpoint) =>
    [
        RoutePlugin(IgnoreHost, endpoint, Propagation("[]", "[\"preserve\"]", "w3c")),
        RoutePlugin(W3cHost, endpoint, Propagation(AllExtractors, "[\"preserve\",\"w3c\"]", "b3-single")),
        RoutePlugin(DatadogHost, endpoint, Propagation(ReorderedExtractors, "[\"preserve\",\"datadog\"]", "datadog")),
        RoutePlugin(InstanaHost, endpoint, Propagation(ReorderedExtractors, "[\"preserve\",\"instana\"]", "instana")),
        RoutePlugin(NoPreserveHost, endpoint, Propagation("[\"b3\"]", "[\"w3c\"]", "w3c")),
        RoutePlugin(ClearHost, endpoint, "\"propagation\":{\"extract\":[\"w3c\",\"ot\"],\"inject\":[\"preserve\"],\"clear\":[\"ot-tracer-traceid\",\"ot-tracer-spanid\",\"ot-tracer-sampled\"],\"default_format\":\"b3\"}"),
    ];

    private static string Propagation(string extract, string inject, string defaultFormat) =>
        "\"propagation\":" + $$"""{"extract":{{extract}},"inject":{{inject}},"default_format":"{{defaultFormat}}"}""";

    private static string RoutePlugin(string host, string endpoint, string settings) =>
        ZipkinConfigs.Route(host + "-route", host, "", ZipkinConfigs.Plugin($$"""{"sample_ratio":1,"http_endpoint":"{{endpoint}}",{{settings}}}"""));
}
