using System.Globalization;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Observability.Prometheus;

public sealed class PrometheusExporter
{
    public const string ContentType = "text/plain; charset=UTF-8";

    private const string Subsystem = "http";

    private readonly string _nodeId;
    private readonly string _version;
    private readonly IGatewayStatistics? _statistics;

    internal PrometheusExporter(PrometheusMetrics metrics, PluginServices services)
    {
        Metrics = metrics;
        _nodeId = services.NodeId;
        _version = WoodRun.Core.ProductVersion.Current;
        _statistics = services.Statistics;
        metrics.Registry.Set(metrics.NodeInfo, [_nodeId, _version], 1);
    }

    internal PrometheusMetrics Metrics { get; }

    internal bool IsEnabled { get; set; }

    internal bool ExportUpstreamHealth { get; set; }

    public string Collect()
    {
        var registry = Metrics.Registry;
        foreach (var (state, value) in _statistics?.Connections() ?? new Dictionary<string, long>())
        {
            registry.Set(Metrics.Connections, [_nodeId, Subsystem, state], value);
        }

        if (_statistics?.Connections().TryGetValue("total", out var total) == true)
        {
            registry.Set(Metrics.Requests, [_nodeId, Subsystem], total);
        }

        registry.Set(Metrics.Timers, ["running"], 0);
        registry.Set(Metrics.Timers, ["pending"], 0);
        registry.Set(Metrics.DatastoreReachable, [], 1);
        registry.Set(Metrics.WorkerMemory, [_nodeId, Environment.ProcessId.ToString(CultureInfo.InvariantCulture), Subsystem], GC.GetTotalMemory(forceFullCollection: false));
        if (ExportUpstreamHealth)
        {
            UpstreamHealth(registry);
        }

        return registry.Render(localOnly: !IsEnabled);
    }

    private void UpstreamHealth(MetricsRegistry registry)
    {
        registry.Reset(Metrics.UpstreamTargetHealth);
        foreach (var report in _statistics?.UpstreamHealth() ?? [])
        {
            foreach (var state in new[] { "healthchecks_off", "healthy", "unhealthy", "dns_error" })
            {
                registry.Set(Metrics.UpstreamTargetHealth, [report.Upstream, report.Target, report.Address ?? "", state, Subsystem], report.State == state ? 1 : 0);
            }
        }
    }
}
