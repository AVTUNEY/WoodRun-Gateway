using WoodRun.Pdk.Context;
using WoodRun.Pdk.Logging;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Observability.Prometheus;

internal sealed class PrometheusPlugin(PrometheusConfig config, PrometheusMetrics metrics) : IPluginHandler, ILogPhase
{
    public PrometheusConfig Config { get; } = config;

    public void Log(PluginContext context)
    {
        var sample = context.SerializeEdits.Count == 0
            ? PrometheusSample.FromContext(context, Config.PerConsumer)
            : PrometheusSample.FromMessage(LogSerializer.Serialize(context), Config.PerConsumer);
        if (sample is null)
        {
            return;
        }

        var registry = metrics.Registry;
        if (Config.BandwidthMetrics)
        {
            Bandwidth(registry, sample, sample.RequestSize, "ingress");
            Bandwidth(registry, sample, sample.ResponseSize, "egress");
        }

        if (Config.StatusCodeMetrics)
        {
            var source = context.Response.Source == ResponseSource.Service ? "service" : "gateway";
            registry.Increment(metrics.Status, [sample.Service, sample.Route, context.Response.Status.ToString(System.Globalization.CultureInfo.InvariantCulture), source, sample.Workspace, sample.Consumer]);
        }

        if (Config.LatencyMetrics)
        {
            Observe(registry, metrics.RequestLatency, sample.RequestLatency, sample);
            Observe(registry, metrics.UpstreamLatency, sample.ProxyLatency, sample);
            Observe(registry, metrics.GatewayLatency, sample.GatewayLatency, sample);
        }
    }

    private void Bandwidth(MetricsRegistry registry, PrometheusSample sample, double? size, string direction)
    {
        if (size is { } bytes && bytes > 0)
        {
            registry.Increment(metrics.Bandwidth, [sample.Service, sample.Route, direction, sample.Workspace, sample.Consumer], bytes);
        }
    }

    private static void Observe(MetricsRegistry registry, MetricFamily family, double? value, PrometheusSample sample)
    {
        if (value is { } number && number >= 0)
        {
            registry.Observe(family, [sample.Service, sample.Route, sample.Workspace], number);
        }
    }
}
