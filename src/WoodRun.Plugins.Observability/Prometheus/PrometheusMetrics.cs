namespace WoodRun.Plugins.Observability.Prometheus;

internal sealed class PrometheusMetrics
{
    public const string Prefix = "woodrun_";

    private static readonly double[] _gatewayLatencyBuckets = [1, 2, 5, 7, 10, 15, 20, 30, 50, 75, 100, 200, 500, 750, 1000, 3000, 6000];
    private static readonly double[] _upstreamLatencyBuckets = [25, 50, 80, 100, 250, 400, 700, 1000, 2000, 5000, 10000, 30000, 60000];
    private static readonly string[] _routeLabels = ["service", "route", "workspace"];

    public PrometheusMetrics()
    {
        Registry = new MetricsRegistry(Prefix);
        Connections = Registry.Register(new MetricFamily("nginx_connections_total", "Number of connections by subsystem", MetricKind.Gauge, ["node_id", "subsystem", "state"]));
        Requests = Registry.Register(new MetricFamily("nginx_requests_total", "Number of requests total", MetricKind.Gauge, ["node_id", "subsystem"]));
        Timers = Registry.Register(new MetricFamily("nginx_timers", "Number of nginx timers", MetricKind.Gauge, ["state"]));
        DatastoreReachable = Registry.Register(new MetricFamily("datastore_reachable", "Datastore reachable from WoodRun, 0 is unreachable", MetricKind.Gauge, []));
        NodeInfo = Registry.Register(new MetricFamily("node_info", "WoodRun Node metadata information", MetricKind.Gauge, ["node_id", "version"]));
        UpstreamTargetHealth = Registry.Register(new MetricFamily("upstream_target_health", "Health status of targets of upstream. States = healthchecks_off|healthy|unhealthy|dns_error, value is 1 when state is populated.", MetricKind.Gauge, ["upstream", "target", "address", "state", "subsystem"]));
        WorkerMemory = Registry.Register(new MetricFamily("memory_workers_lua_vms_bytes", "Allocated bytes in worker Lua VM", MetricKind.Gauge, ["node_id", "pid", "gateway_subsystem"]));
        Status = Registry.Register(new MetricFamily("http_requests_total", "HTTP status codes per consumer/service/route in WoodRun", MetricKind.Counter, ["service", "route", "code", "source", "workspace", "consumer"]));
        GatewayLatency = Registry.Register(new MetricFamily("gateway_latency_ms", "Latency added by WoodRun and enabled plugins for each service/route in WoodRun", MetricKind.Histogram, _routeLabels, _gatewayLatencyBuckets));
        UpstreamLatency = Registry.Register(new MetricFamily("upstream_latency_ms", "Latency added by upstream response for each service/route in WoodRun", MetricKind.Histogram, _routeLabels, _upstreamLatencyBuckets));
        RequestLatency = Registry.Register(new MetricFamily("request_latency_ms", "Total latency incurred during requests for each service/route in WoodRun", MetricKind.Histogram, _routeLabels, _upstreamLatencyBuckets));
        Bandwidth = Registry.Register(new MetricFamily("bandwidth_bytes", "Total bandwidth (ingress/egress) throughput in bytes", MetricKind.Counter, ["service", "route", "direction", "workspace", "consumer"]));
        Errors = Registry.Register(new MetricFamily("nginx_metric_errors_total", "Number of nginx-lua-prometheus errors", MetricKind.Counter, []));
        Registry.Increment(Errors, [], 0);
    }

    public MetricsRegistry Registry { get; }

    public MetricFamily Connections { get; }

    public MetricFamily Requests { get; }

    public MetricFamily Timers { get; }

    public MetricFamily DatastoreReachable { get; }

    public MetricFamily NodeInfo { get; }

    public MetricFamily UpstreamTargetHealth { get; }

    public MetricFamily WorkerMemory { get; }

    public MetricFamily Status { get; }

    public MetricFamily GatewayLatency { get; }

    public MetricFamily UpstreamLatency { get; }

    public MetricFamily RequestLatency { get; }

    public MetricFamily Bandwidth { get; }

    public MetricFamily Errors { get; }
}
