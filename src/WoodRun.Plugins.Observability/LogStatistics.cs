namespace WoodRun.Plugins.Observability;

internal static class LogStatistics
{
    public const string GatewayLatency = "gateway_latency";
    public const string Latency = "latency";
    public const string RequestCount = "request_count";
    public const string RequestSize = "request_size";
    public const string ResponseSize = "response_size";
    public const string UpstreamLatency = "upstream_latency";

    private const double OneRequest = 1;

    public static IReadOnlyList<string> Names { get; } = [GatewayLatency, Latency, RequestCount, RequestSize, ResponseSize, UpstreamLatency];

    public static string? StatName(string metric) => metric switch
    {
        RequestSize => "request.size",
        ResponseSize => "response.size",
        Latency => "latency",
        UpstreamLatency => "upstream_latency",
        GatewayLatency => "gateway_latency",
        RequestCount => "request.count",
        _ => null,
    };

    public static double? Value(string metric, MetricsLogEntry entry) => metric switch
    {
        RequestSize => entry.RequestSize,
        ResponseSize => entry.ResponseSize,
        Latency => entry.RequestLatency,
        UpstreamLatency => entry.ProxyLatency,
        GatewayLatency => entry.GatewayLatency,
        RequestCount => OneRequest,
        _ => null,
    };
}
